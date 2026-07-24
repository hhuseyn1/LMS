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
    ILogger<ExamService> logger) : IExamService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IFileStorageService _fileStorage = fileStorage;
    private readonly IEmailService _emailService = emailService;
    private readonly ITrackEnrollmentService _trackEnrollmentService = trackEnrollmentService;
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

        if (!string.IsNullOrEmpty(exam.ExamProjectGuidePath))
            _fileStorage.Delete(exam.ExamProjectGuidePath);

        var safeOriginalName = Path.GetFileName(fileName);
        exam.ExamProjectGuidePath = await _fileStorage.SaveAsync(fileStream, "uploads/exam-guides", fileName);
        exam.ExamProjectGuideOriginalFileName = safeOriginalName;
        exam.ExamProjectGuideContentType = string.IsNullOrWhiteSpace(contentType)
            ? MimeTypeMap.GetMimeType(safeOriginalName)
            : contentType;
        await _context.SaveChangesAsync();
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

        // The current attempt is the row with the highest AttemptNumber for this student+exam.
        var latest = await _context.ExamSubmissions
            .Where(submission => submission.ExamId == examId && submission.StudentId == studentId)
            .OrderByDescending(submission => submission.AttemptNumber)
            .FirstOrDefaultAsync();

        // An ungraded current attempt is still editable before the deadline: replace it in place
        // rather than spawning a new attempt (preserves the pre-grading "fix my upload" flow).
        if (latest is not null && latest.Grade is null)
        {
            if (now > exam.Deadline)
                throw new ParameterValidationException("The deadline has passed; you cannot update your submission.");

            if (!string.IsNullOrEmpty(latest.FilePath))
                _fileStorage.Delete(latest.FilePath);

            latest.FilePath = await _fileStorage.SaveAsync(fileStream, "uploads/exam-submissions", fileName);
            latest.Note = note;
            latest.SubmittedAt = now;
            await _context.SaveChangesAsync();
            return latest.Id;
        }

        // First-ever submission is deadline-bound. A retake (the current attempt is already graded)
        // is not: the grade is the teacher's implicit go-ahead, so a new attempt is always allowed.
        if (latest is null && now > exam.Deadline)
            throw new ParameterValidationException("The deadline has passed.");

        var attemptNumber = (latest?.AttemptNumber ?? 0) + 1;
        var path = await _fileStorage.SaveAsync(fileStream, "uploads/exam-submissions", fileName);
        var submission = new ExamSubmission(examId, studentId, path, attemptNumber, note);
        _context.ExamSubmissions.Add(submission);
        await _context.SaveChangesAsync();
        return submission.Id;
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

        // Re-evaluate track completion for the graded student. Isolated: a failure here must
        // never fail the grading operation, which has already been persisted above.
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

    public async Task<Page<ExamModel>> GetExamsForGroupAsync(Guid groupId, int skip = 0, int take = 15)
    {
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

    public async Task<Page<ExamSubmissionModel>> GetExamSubmissionsAsync(Guid examId, int skip = 0, int take = 15)
    {
        take = Math.Clamp(take, 0, 50);
        if (take == 0)
            return new Page<ExamSubmissionModel>();

        if (await _context.Exams.FirstOrDefaultAsync(exam => exam.Id == examId) is null)
            throw new ExamNotFoundException(examId);

        // The grading list shows one row per student — their current (highest AttemptNumber)
        // attempt. Earlier attempts are reachable through GetExamAttemptsAsync.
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

        // A student may only read their own attempts; staff already passed the access check above.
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
        var user = await _context.Users.AsNoTracking()
            .FirstOrDefaultAsync(dbUser => dbUser.Id == userId)
            ?? throw new UserNotFoundException(userId);

        switch (user.Role)
        {
            case Roles.Admin:
            case Roles.Manager:
                return;
            case Roles.Teacher:
                {
                    var ok = await _context.Groups.AnyAsync(
                        group => group.Id == exam.GroupId && group.Teachers.Any(teacher => teacher.Id == userId));
                    if (!ok)
                        throw new ForbiddenException();
                    return;
                }
            case Roles.Student:
                {
                    var student = await _context.Students.AsNoTracking()
                        .FirstOrDefaultAsync(dbStudent => dbStudent.Id == userId);
                    if (student?.GroupId != exam.GroupId)
                        throw new ForbiddenException();
                    return;
                }
            default:
                throw new ForbiddenException();
        }
    }

    // Admin-only destructive escape hatch: erases the student's ENTIRE attempt history for the
    // exam (all attempts + their files), not just the referenced attempt. Requires an explicit
    // confirmation because it is irreversible and loses graded history.
    public async Task ResetExamSubmissionAsync(Guid submissionId, bool confirmDeleteAllAttempts)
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
            if (!string.IsNullOrEmpty(attempt.FilePath))
                _fileStorage.Delete(attempt.FilePath);
        }

        _context.ExamSubmissions.RemoveRange(attempts);
        await _context.SaveChangesAsync();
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

        // A superseded attempt is read-only history — only the current (latest) attempt is the
        // student's to delete.
        var hasNewerAttempt = await _context.ExamSubmissions
            .AnyAsync(s => s.ExamId == submission.ExamId
                && s.StudentId == studentId
                && s.AttemptNumber > submission.AttemptNumber);
        if (hasNewerAttempt)
            throw new ParameterValidationException("Cannot delete a past attempt once a newer attempt exists.");

        if (submission.Exam is not null && DateTime.UtcNow > submission.Exam.Deadline)
            throw new ParameterValidationException("The deadline has passed; you cannot delete your submission.");

        if (!string.IsNullOrEmpty(submission.FilePath))
            _fileStorage.Delete(submission.FilePath);

        _context.ExamSubmissions.Remove(submission);
        await _context.SaveChangesAsync();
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
