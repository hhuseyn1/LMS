using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Application.Services;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using LMS.Infrastructure.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LMS.Infrastructure.Services;

public class ExamService(
    ApplicationDbContext context,
    IFileStorageService fileStorage,
    IEmailService emailService,
    ITrackEnrollmentService trackEnrollmentService,
    IAccessService accessService,
    ILogger<ExamService> logger) : IExamService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IFileStorageService _fileStorage = fileStorage;
    private readonly IEmailService _emailService = emailService;
    private readonly ITrackEnrollmentService _trackEnrollmentService = trackEnrollmentService;
    private readonly IAccessService _accessService = accessService;
    private readonly ILogger<ExamService> _logger = logger;

    public async Task<Guid> CreateExamAsync(CreateExamRequest request, Guid createdByUserId)
    {
        var deadlineUtc = ToUtc(DeadlineHelper.ToEndOfDay(request.Deadline));
        if (deadlineUtc <= DateTime.UtcNow)
            throw new ParameterValidationException("Deadline must be in the future.");

        var creator = await _context.Users.AsNoTracking()
            .FirstOrDefaultAsync(dbUser => dbUser.Id == createdByUserId)
            ?? throw new UserNotFoundException(createdByUserId);

        if (creator.Role is not (Roles.Admin or Roles.Manager))
            throw new ForbiddenException();

        if (await _context.Groups.FirstOrDefaultAsync(group => group.Id == request.GroupId) is null)
            throw new GroupNotFoundException(request.GroupId);

        var exam = new Exam(request.Title!.Trim(), request.GroupId, deadlineUtc, createdByUserId);
        _context.Exams.Add(exam);

        await _context.SaveChangesAsync();
        return exam.Id;
    }

    public async Task UploadExamProjectGuideAsync(Guid examId, Stream fileStream, string fileName, string? contentType, Guid teacherId)
    {
        var exam = await _context.Exams.FirstOrDefaultAsync(exam => exam.Id == examId)
            ?? throw new ExamNotFoundException(examId);

        var inGroup = await _context.Groups.AnyAsync(
            group => group.Id == exam.GroupId && group.Teachers.Any(teacher => teacher.Id == teacherId));

        if (!inGroup)
            throw new ForbiddenException();

        FileValidationHelper.ValidateAttachment(fileName, fileStream.CanSeek ? fileStream.Length : 0);

        var previousPath = exam.ExamProjectGuidePath;

        var safeOriginalName = Path.GetFileName(fileName);
        exam.ExamProjectGuidePath = await _fileStorage.SaveAsync(fileStream, "uploads/exam-guides", fileName);
        exam.ExamProjectGuideOriginalFileName = safeOriginalName;
        exam.ExamProjectGuideContentType = string.IsNullOrWhiteSpace(contentType)
            ? MimeTypeMap.GetMimeType(safeOriginalName)
            : contentType;
        await SaveOrDiscardFileAsync(exam.ExamProjectGuidePath);

        if (!string.IsNullOrEmpty(previousPath))
            _fileStorage.Delete(previousPath);
    }

    public async Task<Guid> SubmitExamAsync(Guid studentId, Guid examId, Stream fileStream, string fileName, string? note)
    {
        var exam = await _context.Exams.FirstOrDefaultAsync(exam => exam.Id == examId)
            ?? throw new ExamNotFoundException(examId);

        var student = await _context.Students.FirstOrDefaultAsync(dbStudent => dbStudent.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (student.GroupId is null || student.GroupId != exam.GroupId)
            throw new UnauthorizedAccessException("Student does not belong to this exam's group.");

        FileValidationHelper.ValidateAttachment(fileName, fileStream.CanSeek ? fileStream.Length : 0);

        var now = DateTime.UtcNow;

        var latest = await _context.ExamSubmissions
            .Where(submission => submission.ExamId == examId && submission.StudentId == studentId)
            .OrderByDescending(submission => submission.AttemptNumber)
            .FirstOrDefaultAsync();

        if (latest is not null && latest.Grade is null)
        {
            if (now > exam.Deadline)
                throw new ParameterValidationException("The deadline has passed; you cannot update your submission.");

            var previousPath = latest.FilePath;

            latest.FilePath = await _fileStorage.SaveAsync(fileStream, "uploads/exam-submissions", fileName);
            latest.FileVersion++;
            latest.Note = note;
            latest.SubmittedAt = now;
            await SaveOrDiscardFileAsync(latest.FilePath);

            if (!string.IsNullOrEmpty(previousPath))
                _fileStorage.Delete(previousPath);

            return latest.Id;
        }

        if (now > exam.Deadline)
            throw new ParameterValidationException("The deadline has passed; new attempts are no longer accepted.");

        var attemptNumber = (latest?.AttemptNumber ?? 0) + 1;
        var path = await _fileStorage.SaveAsync(fileStream, "uploads/exam-submissions", fileName);
        var submission = new ExamSubmission(examId, studentId, path, attemptNumber, note);
        _context.ExamSubmissions.Add(submission);

        // This fails when a concurrent attempt took the same attempt number.
        await SaveOrDiscardFileAsync(path);

        return submission.Id;
    }

    /// <summary>Saves the changes. If that fails, the file that was just stored is removed again.</summary>
    private async Task SaveOrDiscardFileAsync(string newFile)
    {
        try
        {
            await _context.SaveChangesAsync();
        }
        catch
        {
            _fileStorage.Delete(newFile);
            throw;
        }
    }

    public async Task GradeExamSubmissionAsync(Guid submissionId, GradeExamSubmissionRequest request, Guid teacherId)
    {
        var submission = await _context.ExamSubmissions
            .Include(examSubmission => examSubmission.Exam)
            .Include(examSubmission => examSubmission.Student)
            .FirstOrDefaultAsync(examSubmission => examSubmission.Id == submissionId)
            ?? throw new ExamSubmissionNotFoundException(submissionId);

        var inGroup = await _context.Groups.AnyAsync(
            group => group.Id == submission.Exam!.GroupId && group.Teachers.Any(teacher => teacher.Id == teacherId));

        if (!inGroup)
            throw new ForbiddenException();

        if (request.FileVersion != submission.FileVersion)
            throw new ParameterValidationException("The student replaced this file. Download the new version before grading.");

        _context.RecordGradeChange(GradeAuditKind.Exam, submission.Id, submission.StudentId, teacherId, submission.Grade, request.Grade);

        submission.Grade = request.Grade;
        submission.TeacherNote = request.TeacherNote;
        submission.GradedByTeacherId = teacherId;
        submission.GradedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        if (submission.Student?.Email is not null)
        {
            try
            {
                _logger.LogInformation("Sending exam grade email to {Email} for submission {SubmissionId}",
                    submission.Student.Email, submissionId);

                await _emailService.SendExamGradeNotificationAsync(
                    submission.Student.Email,
                    $"{submission.Student.Name} {submission.Student.Surname}",
                    submission.Exam!.Title,
                    request.Grade,
                    request.TeacherNote);

                _logger.LogInformation("Exam grade email sent successfully to {Email} for submission {SubmissionId}",
                    submission.Student.Email, submissionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send exam grade email to {Email} for submission {SubmissionId}. Error: {ErrorMessage}",
                    submission.Student?.Email, submissionId, ex.Message);
            }
        }

        try
        {
            await _trackEnrollmentService.EvaluateGroupCompletionAsync(submission.StudentId, submission.Exam!.GroupId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to re-evaluate track completion after grading submission {SubmissionId}.", submissionId);
        }
    }

    public async Task<ExamModel> GetExamByIdAsync(Guid examId, Guid userId)
    {
        var exam = await _context.Exams.AsNoTracking()
            .FirstOrDefaultAsync(exam => exam.Id == examId)
            ?? throw new ExamNotFoundException(examId);

        await EnsureExamAccessAsync(exam, userId);

        return exam.MapToModel();
    }

    public async Task<Page<ExamModel>> GetExamsForGroupAsync(Guid groupId, Guid callerId, Roles callerRole, int skip = 0, int take = 15)
    {
        await _accessService.EnsureGroupAccessAsync(groupId, callerId, callerRole);

        take = Math.Clamp(take, 0, 30);
        if (take == 0)
            return new Page<ExamModel>();

        if (await _context.Groups.FirstOrDefaultAsync(group => group.Id == groupId) is null)
            throw new GroupNotFoundException(groupId);

        var query = _context.Exams.AsNoTracking().Where(exam => exam.GroupId == groupId);
        var count = await query.CountAsync();
        var rows = await query
            .OrderByDescending(exam => exam.Created)
            .Skip(skip)
            .Take(take)
            .ToArrayAsync();

        return new Page<ExamModel> { Count = count, Items = rows.Select(exam => exam.MapToModel()).ToArray() };
    }

    public async Task<Page<ExamModel>> GetExamsForTeacherAsync(Guid teacherId, int skip = 0, int take = 15, Guid? groupId = null)
    {
        take = Math.Clamp(take, 0, 30);
        if (take == 0)
            return new Page<ExamModel>();

        var teacherGroupIds = await _context.Groups
            .Where(group => group.Teachers.Any(teacher => teacher.Id == teacherId))
            .Select(group => group.Id)
            .ToListAsync();

        if (teacherGroupIds.Count == 0)
            return new Page<ExamModel>();

        var query = _context.Exams.AsNoTracking().Where(exam => teacherGroupIds.Contains(exam.GroupId));

        if (groupId.HasValue)
        {
            if (!teacherGroupIds.Contains(groupId.Value))
                return new Page<ExamModel>();
            query = query.Where(exam => exam.GroupId == groupId.Value);
        }

        var count = await query.CountAsync();
        var rows = await query
            .OrderByDescending(exam => exam.Created)
            .Skip(skip)
            .Take(take)
            .ToArrayAsync();

        return new Page<ExamModel> { Count = count, Items = rows.Select(exam => exam.MapToModel()).ToArray() };
    }

    public async Task<Page<ExamModel>> GetExamsForStudentAsync(Guid studentId, int skip = 0, int take = 15)
    {
        take = Math.Clamp(take, 0, 30);
        if (take == 0)
            return new Page<ExamModel>();

        var student = await _context.Students.AsNoTracking()
            .FirstOrDefaultAsync(dbStudent => dbStudent.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (student.GroupId is null)
            return new Page<ExamModel>();

        var query = _context.Exams.AsNoTracking().Where(exam => exam.GroupId == student.GroupId);
        var count = await query.CountAsync();
        var rows = await query
            .OrderByDescending(exam => exam.Deadline)
            .Skip(skip)
            .Take(take)
            .ToArrayAsync();

        return new Page<ExamModel> { Count = count, Items = rows.Select(exam => exam.MapToModel()).ToArray() };
    }

    public async Task<Page<ExamSubmissionModel>> GetExamSubmissionsAsync(Guid examId, Guid callerId, int skip = 0, int take = 15)
    {
        take = Math.Clamp(take, 0, 50);
        if (take == 0)
            return new Page<ExamSubmissionModel>();

        var exam = await _context.Exams.AsNoTracking().FirstOrDefaultAsync(exam => exam.Id == examId)
            ?? throw new ExamNotFoundException(examId);

        await EnsureExamAccessAsync(exam, callerId);

        var query = _context.ExamSubmissions
            .AsNoTracking()
            .Include(submission => submission.Student)
            .Where(submission => submission.ExamId == examId
                && !_context.ExamSubmissions.Any(other => other.ExamId == examId
                    && other.StudentId == submission.StudentId
                    && other.AttemptNumber > submission.AttemptNumber));

        var count = await query.CountAsync();
        var rows = await query
            .OrderBy(submission => submission.Student!.Surname)
            .ThenBy(submission => submission.Student!.Name)
            .Skip(skip)
            .Take(take)
            .ToArrayAsync();

        return new Page<ExamSubmissionModel> { Count = count, Items = rows.Select(submission => submission.MapToModel()).ToArray() };
    }

    public async Task<ExamSubmissionModel[]> GetExamAttemptsAsync(Guid examId, Guid studentId, Guid userId)
    {
        var exam = await _context.Exams.FirstOrDefaultAsync(exam => exam.Id == examId)
            ?? throw new ExamNotFoundException(examId);

        await EnsureExamAccessAsync(exam, userId);

        var caller = await _context.Users.AsNoTracking()
            .FirstOrDefaultAsync(dbUser => dbUser.Id == userId)
            ?? throw new UserNotFoundException(userId);
        if (caller.Role == Roles.Student && studentId != userId)
            throw new ForbiddenException();

        var rows = await _context.ExamSubmissions
            .AsNoTracking()
            .Include(submission => submission.Student)
            .Where(submission => submission.ExamId == examId && submission.StudentId == studentId)
            .OrderBy(submission => submission.AttemptNumber)
            .ToArrayAsync();

        return rows.Select(submission => submission.MapToModel()).ToArray();
    }

    public async Task<Page<ExamSubmissionModel>> GetExamSubmissionsForStudentAsync(Guid studentId, int skip = 0, int take = 15)
    {
        take = Math.Clamp(take, 0, 200);
        if (take == 0)
            return new Page<ExamSubmissionModel>();

        if (!await _context.Students.AsNoTracking().AnyAsync(dbStudent => dbStudent.Id == studentId))
            throw new StudentNotFoundException(studentId);

        var query = _context.ExamSubmissions
            .AsNoTracking()
            .Include(submission => submission.Student)
            .Where(submission => submission.StudentId == studentId)
            .OrderByDescending(submission => submission.SubmittedAt);

        var count = await query.CountAsync();
        var rows = await query
            .Skip(skip)
            .Take(take)
            .ToArrayAsync();

        return new Page<ExamSubmissionModel>
        {
            Count = count,
            Items = rows.Select(submission => submission.MapToModel()).ToArray()
        };
    }

    public async Task<(Stream FileStream, string FileName, string ContentType)> DownloadExamGuideAsync(Guid examId, Guid userId)
    {
        var exam = await _context.Exams.FirstOrDefaultAsync(exam => exam.Id == examId)
            ?? throw new ExamNotFoundException(examId);

        await EnsureExamAccessAsync(exam, userId);

        if (string.IsNullOrEmpty(exam.ExamProjectGuidePath) || !_fileStorage.Exists(exam.ExamProjectGuidePath))
            throw new FileNotFoundException("Exam guide file not found.");

        var storageFileName = Path.GetFileName(exam.ExamProjectGuidePath.TrimEnd('/'));
        var downloadName = !string.IsNullOrWhiteSpace(exam.ExamProjectGuideOriginalFileName)
            ? exam.ExamProjectGuideOriginalFileName!
            : storageFileName;

        var contentType = !string.IsNullOrWhiteSpace(exam.ExamProjectGuideContentType)
            ? exam.ExamProjectGuideContentType!
            : MimeTypeMap.GetMimeType(downloadName);

        var stream = _fileStorage.OpenRead(exam.ExamProjectGuidePath);
        return (stream, downloadName, contentType);
    }

    public async Task<(Stream FileStream, string FileName)> DownloadExamSubmissionAsync(Guid submissionId, Guid userId)
    {
        var submission = await _context.ExamSubmissions
            .Include(examSubmission => examSubmission.Exam)
            .FirstOrDefaultAsync(examSubmission => examSubmission.Id == submissionId)
            ?? throw new ExamSubmissionNotFoundException(submissionId);

        await EnsureExamAccessAsync(submission.Exam!, userId);

        var user = await _context.Users.AsNoTracking()
            .FirstOrDefaultAsync(dbUser => dbUser.Id == userId)
            ?? throw new UserNotFoundException(userId);

        if (user.Role == Roles.Student && submission.StudentId != userId)
            throw new ForbiddenException();

        if (string.IsNullOrEmpty(submission.FilePath) || !_fileStorage.Exists(submission.FilePath))
            throw new FileNotFoundException("Submission file not found.");

        var fileName = Path.GetFileName(submission.FilePath.TrimEnd('/'));
        var stream = _fileStorage.OpenRead(submission.FilePath);
        return (stream, fileName);
    }

    private async Task EnsureExamAccessAsync(Exam exam, Guid userId)
    {
        var role = await _context.Users.AsNoTracking()
            .Where(dbUser => dbUser.Id == userId)
            .Select(dbUser => (Roles?)dbUser.Role)
            .FirstOrDefaultAsync()
            ?? throw new UserNotFoundException(userId);

        await _accessService.EnsureGroupAccessAsync(exam.GroupId, userId, role);
    }

    public async Task ResetExamSubmissionAsync(Guid submissionId, bool confirmDeleteAllAttempts, Guid callerId)
    {
        var submission = await _context.ExamSubmissions
            .FirstOrDefaultAsync(s => s.Id == submissionId)
            ?? throw new ExamSubmissionNotFoundException(submissionId);

        if (!confirmDeleteAllAttempts)
            throw new ParameterValidationException("confirmDeleteAllAttempts",
                "This permanently deletes all of the student's attempts for this exam. Confirm to proceed.");

        var attempts = await _context.ExamSubmissions
            .Where(s => s.ExamId == submission.ExamId && s.StudentId == submission.StudentId)
            .ToListAsync();

        foreach (var attempt in attempts)
        {
            _context.RecordGradeChange(GradeAuditKind.Exam, attempt.Id, attempt.StudentId, callerId, attempt.Grade, null, "Attempts reset");
        }

        _context.ExamSubmissions.RemoveRange(attempts);
        await _context.SaveChangesAsync();

        foreach (var attempt in attempts.Where(attempt => !string.IsNullOrEmpty(attempt.FilePath)))
            _fileStorage.Delete(attempt.FilePath);
    }

    public async Task DeleteMySubmissionAsync(Guid studentId, Guid submissionId)
    {
        var submission = await _context.ExamSubmissions
            .Include(s => s.Exam)
            .FirstOrDefaultAsync(s => s.Id == submissionId)
            ?? throw new ExamSubmissionNotFoundException(submissionId);

        if (submission.StudentId != studentId)
            throw new ForbiddenException();

        if (submission.Grade.HasValue)
            throw new ParameterValidationException("Cannot delete a graded submission.");

        var hasNewerAttempt = await _context.ExamSubmissions
            .AnyAsync(s => s.ExamId == submission.ExamId
                && s.StudentId == studentId
                && s.AttemptNumber > submission.AttemptNumber);
        if (hasNewerAttempt)
            throw new ParameterValidationException("Cannot delete a past attempt once a newer attempt exists.");

        if (submission.Exam is not null && DateTime.UtcNow > submission.Exam.Deadline)
            throw new ParameterValidationException("The deadline has passed; you cannot delete your submission.");

        _context.ExamSubmissions.Remove(submission);
        await _context.SaveChangesAsync();

        if (!string.IsNullOrEmpty(submission.FilePath))
            _fileStorage.Delete(submission.FilePath);
    }

    private static DateTime ToUtc(DateTime dateTime)
    {
        return dateTime.Kind switch
        {
            DateTimeKind.Utc => dateTime,
            DateTimeKind.Local => dateTime.ToUniversalTime(),
            _ => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
        };
    }
}
