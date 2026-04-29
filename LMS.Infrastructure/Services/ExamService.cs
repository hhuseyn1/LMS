using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class ExamService(ApplicationDbContext context) : IExamService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<Guid> CreateExamAsync(CreateExamRequest request, Guid createdByUserId)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ParameterValidationException(nameof(request.Title));

        if (request.Title.Trim().Length > 200)
            throw new ParameterValidationException(nameof(request.Title));

        if (request.GroupId == Guid.Empty)
            throw new ParameterValidationException(nameof(request.GroupId));

        var deadlineUtc = ToUtc(request.Deadline);
        if (deadlineUtc <= DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours))
            throw new ParameterValidationException("Deadline must be in the future.");

        var creator = await _context.Users.AsNoTracking()
            .FirstOrDefaultAsync(dbUser => dbUser.Id == createdByUserId)
            ?? throw new UserNotFoundException(createdByUserId);

        if (creator.Role is not (Roles.Admin or Roles.Manager))
            throw new ForbiddenException();

        if (await _context.Groups.FirstOrDefaultAsync(group => group.Id == request.GroupId) is null)
            throw new GroupNotFoundException(request.GroupId);

        var exam = new Exam(request.Title.Trim(), request.GroupId, deadlineUtc, createdByUserId);
        _context.Exams.Add(exam);

        await _context.SaveChangesAsync();
        return exam.Id;
    }

    public async Task UploadExamProjectGuideAsync(Guid examId, Stream fileStream, string fileName, string? contentType, Guid teacherId)
    {
        if (fileStream is null || string.IsNullOrWhiteSpace(fileName))
            throw new ParameterValidationException("File is required.");

        var exam = await _context.Exams.FirstOrDefaultAsync(exam => exam.Id == examId)
            ?? throw new ExamNotFoundException(examId);

        var inGroup = await _context.Groups.AnyAsync(
            group => group.Id == exam.GroupId && group.Teachers.Any(teacher => teacher.Id == teacherId));

        if (!inGroup)
            throw new ForbiddenException();

        if (!string.IsNullOrEmpty(exam.ExamProjectGuidePath) && File.Exists(exam.ExamProjectGuidePath))
            File.Delete(exam.ExamProjectGuidePath);

        var safeOriginalName = Path.GetFileName(fileName);
        exam.ExamProjectGuidePath = await SaveFileAsync(fileStream, fileName, "uploads/exam-guides");
        exam.ExamProjectGuideOriginalFileName = safeOriginalName;
        exam.ExamProjectGuideContentType = string.IsNullOrWhiteSpace(contentType)
            ? GuessContentTypeFromFileName(safeOriginalName)
            : contentType;
        await _context.SaveChangesAsync();
    }

    public async Task<Guid> SubmitExamAsync(Guid studentId, Guid examId, Stream fileStream, string fileName, string? note)
    {
        if (fileStream is null || string.IsNullOrWhiteSpace(fileName))
            throw new ParameterValidationException("File is required.");

        var exam = await _context.Exams.FirstOrDefaultAsync(exam => exam.Id == examId)
            ?? throw new ExamNotFoundException(examId);

        var student = await _context.Students.FirstOrDefaultAsync(dbStudent => dbStudent.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (student.GroupId is null || student.GroupId != exam.GroupId)
            throw new UnauthorizedAccessException("Student does not belong to this exam's group.");

        var now = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
        var existing = await _context.ExamSubmissions
            .FirstOrDefaultAsync(submission => submission.ExamId == examId && submission.StudentId == studentId);

        if (existing is not null)
        {
            if (now > exam.Deadline)
                throw new ParameterValidationException("The deadline has passed; you cannot update your submission.");

            if (!string.IsNullOrEmpty(existing.FilePath) && File.Exists(existing.FilePath))
                File.Delete(existing.FilePath);

            existing.FilePath = await SaveFileAsync(fileStream, fileName, "uploads/exam-submissions");
            existing.Note = note;
            existing.SubmittedAt = now;
            await _context.SaveChangesAsync();
            return existing.Id;
        }

        if (now > exam.Deadline)
            throw new ParameterValidationException("The deadline has passed.");

        var path = await SaveFileAsync(fileStream, fileName, "uploads/exam-submissions");
        var submission = new ExamSubmission(examId, studentId, path, note);
        _context.ExamSubmissions.Add(submission);
        await _context.SaveChangesAsync();
        return submission.Id;
    }

    public async Task GradeExamSubmissionAsync(Guid submissionId, GradeExamSubmissionRequest request, Guid teacherId)
    {
        if (request.Grade < 1 || request.Grade > 12)
            throw new ParameterValidationException("Grade must be between 1 and 12.");

        var submission = await _context.ExamSubmissions
            .Include(examSubmission => examSubmission.Exam)
            .FirstOrDefaultAsync(examSubmission => examSubmission.Id == submissionId)
            ?? throw new ExamSubmissionNotFoundException(submissionId);

        var inGroup = await _context.Groups.AnyAsync(
            group => group.Id == submission.Exam!.GroupId && group.Teachers.Any(teacher => teacher.Id == teacherId));

        if (!inGroup)
            throw new ForbiddenException();

        submission.Grade = request.Grade;
        submission.TeacherNote = request.TeacherNote;
        submission.GradedByTeacherId = teacherId;
        submission.GradedAt = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
        await _context.SaveChangesAsync();
    }

    public async Task<ExamModel> GetExamByIdAsync(Guid examId)
    {
        var exam = await _context.Exams.AsNoTracking()
            .FirstOrDefaultAsync(exam => exam.Id == examId)
            ?? throw new ExamNotFoundException(examId);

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

        var query = _context.ExamSubmissions
            .AsNoTracking()
            .Include(submission => submission.Student)
            .Where(submission => submission.ExamId == examId);

        var count = await query.CountAsync();
        var rows = await query
            .OrderBy(submission => submission.Student!.Surname)
            .ThenBy(submission => submission.Student!.Name)
            .Skip(skip)
            .Take(take)
            .ToArrayAsync();

        return new Page<ExamSubmissionModel> { Count = count, Items = rows.Select(submission => submission.MapToModel()).ToArray() };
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

        if (string.IsNullOrEmpty(exam.ExamProjectGuidePath) || !File.Exists(exam.ExamProjectGuidePath))
            throw new FileNotFoundException("Exam guide file not found.");

        var storageFileName = Path.GetFileName(exam.ExamProjectGuidePath);
        var downloadName = !string.IsNullOrWhiteSpace(exam.ExamProjectGuideOriginalFileName)
            ? exam.ExamProjectGuideOriginalFileName!
            : storageFileName;

        var contentType = !string.IsNullOrWhiteSpace(exam.ExamProjectGuideContentType)
            ? exam.ExamProjectGuideContentType!
            : GuessContentTypeFromFileName(downloadName);

        var stream = new FileStream(exam.ExamProjectGuidePath, FileMode.Open, FileAccess.Read, FileShare.Read);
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

        if (string.IsNullOrEmpty(submission.FilePath) || !File.Exists(submission.FilePath))
            throw new FileNotFoundException("Submission file not found.");

        var fileName = Path.GetFileName(submission.FilePath);
        var stream = new FileStream(submission.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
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

    private static string GuessContentTypeFromFileName(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".zip" => "application/zip",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => "application/octet-stream"
        };
    }

    private static async Task<string> SaveFileAsync(Stream fileStream, string originalFileName, string folder)
    {
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid()}_{Path.GetFileName(originalFileName)}";
        var fullPath = Path.Combine(folder, fileName);

        await using var fs = new FileStream(fullPath, FileMode.Create);
        await fileStream.CopyToAsync(fs);

        return fullPath.Replace("\\", "/");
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
