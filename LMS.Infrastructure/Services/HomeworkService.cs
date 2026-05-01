using LMS.Application.Interfaces;
using LMS.Application.Models.Requests;
using LMS.Application.Settings;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LMS.Infrastructure.Services;

public class HomeworkService(
    ApplicationDbContext context,
    IWebHostEnvironment env,
    IOptionsSnapshot<PaginationSettings> paginationOptions,
    IOptionsSnapshot<GradingSettings> gradingOptions) : IHomeworkService
{
    private const string DefaultBannerPath = "/uploads/defaults/homework-banner.png";

    private readonly ApplicationDbContext _context = context;
    private readonly IWebHostEnvironment _env = env;
    private readonly PaginationSettings _pagination = paginationOptions.Value;
    private readonly GradingSettings _grading = gradingOptions.Value;

    public async Task<Page<HomeworkModel>> GetHomeworksAsync(int skip = 0, int take = 15, Guid? groupId = null, Guid? lessonId = null, bool? activeOnly = null)
    {
        take = Math.Clamp(take, 0, _pagination.MaxPageSize);
        if (take == 0) return new Page<HomeworkModel>();

        var query = _context.Homeworks
            .Include(homework => homework.Group)
            .Include(homework => homework.Lesson)
            .Include(homework => homework.CreatedByTeacher)
            .Include(homework => homework.Submissions)
            .AsNoTracking();

        if (groupId.HasValue)
            query = query.Where(homework => homework.GroupId == groupId.Value);

        if (lessonId.HasValue)
            query = query.Where(homework => homework.LessonId == lessonId.Value);

        if (activeOnly == true)
            query = query.Where(homework => homework.Deadline > DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours));

        var count = await query.CountAsync();

        var items = await query
            .OrderByDescending(homework => homework.Created)
            .Skip(skip)
            .Take(take)
            .Select(homework => homework.MapToModel())
            .ToArrayAsync();

        return new Page<HomeworkModel> { Count = count, Items = items };
    }

    public async Task<HomeworkDetailModel> GetHomeworkByIdAsync(Guid homeworkId)
    {
        var homework = await _context.Homeworks
            .Include(homework => homework.Group)
            .Include(homework => homework.Lesson)
            .Include(homework => homework.CreatedByTeacher)
            .Include(homework => homework.Submissions)
                .ThenInclude(submission => submission.Student)
            .Include(homework => homework.Submissions)
                .ThenInclude(submission => submission.GradedByTeacher)
            .AsNoTracking()
            .FirstOrDefaultAsync(homework => homework.Id == homeworkId)
            ?? throw new HomeworkNotFoundException(homeworkId);

        return homework.MapToDetailModel();
    }

    public async Task<Page<HomeworkModel>> GetHomeworksForTeacherAsync(Guid teacherId, int skip = 0, int take = 15, Guid? groupId = null, bool? activeOnly = null)
    {
        take = Math.Clamp(take, 0, _pagination.MaxPageSize);

        if (take == 0)
            return new Page<HomeworkModel>();

        var teacherGroupIds = await _context.Groups
            .Where(group => group.Teachers.Any(teacher => teacher.Id == teacherId))
            .Select(group => group.Id)
            .ToListAsync();

        if (teacherGroupIds.Count == 0)
            return new Page<HomeworkModel>();

        var query = _context.Homeworks
            .Include(homework => homework.Group)
            .Include(homework => homework.Lesson)
            .Include(homework => homework.CreatedByTeacher)
            .Include(homework => homework.Submissions)
            .AsNoTracking()
            .Where(homework => teacherGroupIds.Contains(homework.GroupId));

        if (groupId.HasValue)
        {
            if (!teacherGroupIds.Contains(groupId.Value))
                return new Page<HomeworkModel>();

            query = query.Where(homework => homework.GroupId == groupId.Value);
        }

        if (activeOnly == true)
            query = query.Where(homework => homework.Deadline > DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours));

        var count = await query.CountAsync();

        var items = await query
            .OrderByDescending(homework => homework.Created)
            .Skip(skip)
            .Take(take)
            .Select(homework => homework.MapToModel())
            .ToArrayAsync();

        return new Page<HomeworkModel> { Count = count, Items = items };
    }

    public async Task<Guid> CreateHomeworkAsync(CreateHomeworkRequest request, Guid teacherId)
    {
        var groupExists = await _context.Groups.AnyAsync(group => group.Id == request.GroupId!.Value);
        if (!groupExists)
            throw new GroupNotFoundException(request.GroupId!.Value);

        if (request.LessonId.HasValue)
        {
            var lessonExists = await _context.Lessons.AnyAsync(lesson => lesson.Id == request.LessonId.Value);
            if (!lessonExists)
                throw new LessonNotFoundException(request.LessonId.Value);
        }

        var teacherExists = await _context.Teachers.AnyAsync(teacher => teacher.Id == teacherId);
        if (!teacherExists)
            throw new TeacherNotFoundException(teacherId);

        var filePath = await SaveFileAsync(request.File!, request.FileName!, "uploads/homeworks");
        var bannerPath = await SaveBannerAsync(request.Banner, request.BannerFileName);

        var homework = new Homework(
            title: request.Title!,
            comment: request.Comment,
            deadline: ToUtc(request.Deadline!.Value),
            file: filePath,
            groupId: request.GroupId!.Value,
            lessonId: request.LessonId,
            createdByTeacherId: teacherId,
            banner: bannerPath
        );

        _context.Homeworks.Add(homework);
        await _context.SaveChangesAsync();

        return homework.Id;
    }

    public async Task UpdateHomeworkAsync(Guid homeworkId, UpdateHomeworkRequest request)
    {
        var homework = await _context.Homeworks.FirstOrDefaultAsync(homework => homework.Id == homeworkId)
            ?? throw new HomeworkNotFoundException(homeworkId);

        if (!string.IsNullOrWhiteSpace(request.Title))
            homework.Title = request.Title;

        if (request.Comment is not null)
            homework.Comment = request.Comment;

        if (request.Deadline.HasValue)
            homework.Deadline = ToUtc(request.Deadline.Value);

        if (request.LessonId.HasValue)
            homework.LessonId = request.LessonId.Value;

        if (request.File is not null)
        {
            DeletePhysicalFile(homework.File);
            homework.File = await SaveFileAsync(request.File, request.FileName!, "uploads/homeworks");
        }

        if (request.Banner is not null)
        {
            DeletePhysicalFile(homework.Banner);
            homework.Banner = await SaveBannerAsync(request.Banner, request.BannerFileName);
        }

        homework.Modified = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);

        await _context.SaveChangesAsync();
    }

    public async Task DeleteHomeworkAsync(Guid homeworkId)
    {
        var homework = await _context.Homeworks
            .Include(homework => homework.Submissions)
            .FirstOrDefaultAsync(homework => homework.Id == homeworkId)
            ?? throw new HomeworkNotFoundException(homeworkId);

        DeletePhysicalFile(homework.File);
        DeletePhysicalFile(homework.Banner);

        foreach (var submission in homework.Submissions)
        {
            DeletePhysicalFile(submission.File);
        }

        _context.Homeworks.Remove(homework);
        await _context.SaveChangesAsync();
    }

    public async Task<Page<HomeworkSubmissionModel>> GetSubmissionsAsync(Guid homeworkId, int skip = 0, int take = 15, SubmissionStatus? status = null)
    {
        take = Math.Clamp(take, 0, _pagination.MaxPageSize);
        if (take == 0) return new Page<HomeworkSubmissionModel>();

        var query = _context.HomeworkSubmissions
            .Include(submission => submission.Student)
            .Include(submission => submission.GradedByTeacher)
            .AsNoTracking()
            .Where(submission => submission.HomeworkId == homeworkId);

        if (status.HasValue)
            query = query.Where(submission => submission.Status == status.Value);

        var count = await query.CountAsync();

        var items = await query
            .OrderByDescending(submission => submission.Created)
            .Skip(skip)
            .Take(take)
            .Select(submission => submission.MapToModel())
            .ToArrayAsync();

        return new Page<HomeworkSubmissionModel> { Count = count, Items = items };
    }

    public async Task<Guid> SubmitHomeworkAsync(Guid studentId, Guid homeworkId, SubmitHomeworkRequest request)
    {
        var homework = await _context.Homeworks.FirstOrDefaultAsync(homework => homework.Id == homeworkId)
            ?? throw new HomeworkNotFoundException(homeworkId);

        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (student.GroupId is null || student.GroupId != homework.GroupId)
            throw new UnauthorizedAccessException("Student does not belong to this group");

        var existingSubmission = await _context.HomeworkSubmissions
            .FirstOrDefaultAsync(submission => submission.HomeworkId == homeworkId && submission.StudentId == studentId);

        if (existingSubmission is not null)
        {   

            if (existingSubmission.Status == SubmissionStatus.Rejected ||
            existingSubmission.Status == SubmissionStatus.Graded)
            {
                if (request.File is null)
                    throw new ParameterValidationException(nameof(request.File));

                DeletePhysicalFile(existingSubmission.File);

                existingSubmission.File = await SaveFileAsync(request.File, request.FileName!, "uploads/submissions");
                existingSubmission.Note = request.Note;
                existingSubmission.Status = SubmissionStatus.Pending;
                existingSubmission.Point = null;
                existingSubmission.TeacherNote = null;
                existingSubmission.GradedAt = null;
                existingSubmission.GradedByTeacherId = null;
                existingSubmission.RejectionReason = null;
                existingSubmission.RejectedAt = null;
                existingSubmission.Modified = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);

                await _context.SaveChangesAsync();
                return existingSubmission.Id;
            }
            else
            {
                throw new ParameterValidationException("Homework already submitted");
            }
        }

        if (DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours) > homework.Deadline)
            throw new ParameterValidationException("Deadline has passed");

        if (request.File is null)
            throw new ParameterValidationException(nameof(request.File));

        var filePath = await SaveFileAsync(request.File, request.FileName!, "uploads/submissions");

        var submission = new HomeworkSubmission(homeworkId, studentId, filePath, request.Note);
        _context.HomeworkSubmissions.Add(submission);
        await _context.SaveChangesAsync();

        return submission.Id;
    }

    public async Task GradeSubmissionAsync(Guid submissionId, GradeSubmissionRequest request, Guid teacherId)
    {
        if (!request.Point.HasValue)
            throw new ParameterValidationException(nameof(request.Point));

        if (request.Point < _grading.MinMark || request.Point > _grading.MaxMark)
            throw new ParameterValidationException($"Point must be between {_grading.MinMark} and {_grading.MaxMark}");

        var submission = await _context.HomeworkSubmissions
            .FirstOrDefaultAsync(submission => submission.Id == submissionId)
            ?? throw new HomeworkSubmissionNotFoundException(submissionId);

        submission.Point = request.Point.Value;
        submission.TeacherNote = request.Note;
        submission.Status = SubmissionStatus.Graded;
        submission.GradedAt = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
        submission.GradedByTeacherId = teacherId;
        submission.Modified = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);

        await _context.SaveChangesAsync();
    }

    public async Task RejectSubmissionAsync(Guid submissionId, RejectSubmissionRequest request, Guid teacherId)
    {
        var submission = await _context.HomeworkSubmissions
            .FirstOrDefaultAsync(submission => submission.Id == submissionId)
            ?? throw new HomeworkSubmissionNotFoundException(submissionId);

        submission.Status = SubmissionStatus.Rejected;
        submission.RejectionReason = request.Reason;
        submission.RejectedAt = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
        submission.Point = null;
        submission.TeacherNote = null;
        submission.GradedAt = null;
        submission.GradedByTeacherId = teacherId;
        submission.Modified = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);

        await _context.SaveChangesAsync();
    }

    public async Task DeleteSubmissionAsync(Guid submissionId)
    {
        var submission = await _context.HomeworkSubmissions
            .FirstOrDefaultAsync(submission => submission.Id == submissionId)
            ?? throw new HomeworkSubmissionNotFoundException(submissionId);

        DeletePhysicalFile(submission.File);

        _context.HomeworkSubmissions.Remove(submission);
        await _context.SaveChangesAsync();
    }

    public async Task<(Stream FileStream, string FileName)> DownloadHomeworkFileAsync(Guid homeworkId)
    {
        var homework = await _context.Homeworks.FirstOrDefaultAsync(homework => homework.Id == homeworkId)
            ?? throw new HomeworkNotFoundException(homeworkId);

        return OpenStoredFile(homework.File, "Homework file not found");
    }

    public async Task<(Stream FileStream, string FileName)> DownloadSubmissionFileAsync(Guid submissionId)
    {
        var submission = await _context.HomeworkSubmissions.FirstOrDefaultAsync(submission => submission.Id == submissionId)
            ?? throw new HomeworkSubmissionNotFoundException(submissionId);

        return OpenStoredFile(submission.File, "Submission file not found");
    }

    public async Task<(Stream FileStream, string FileName)> DownloadMySubmissionFileAsync(Guid studentId, Guid homeworkId)
    {
        var submission = await _context.HomeworkSubmissions
            .AsNoTracking()
            .FirstOrDefaultAsync(submission => submission.HomeworkId == homeworkId && submission.StudentId == studentId)
            ?? throw new HomeworkSubmissionNotFoundException(homeworkId);

        return OpenStoredFile(submission.File, "Submission file not found");
    }

    private async Task<string> SaveFileAsync(Stream content, string originalFileName, string relativeFolder)
    {
        var folder = ResolveStoragePath(relativeFolder);

        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid()}_{Path.GetFileName(originalFileName)}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await content.CopyToAsync(stream);

        return $"/{relativeFolder.Replace("\\", "/").TrimStart('/')}/{fileName}";
    }

    private async Task<string> SaveBannerAsync(Stream? bannerStream, string? bannerFileName)
    {
        if (bannerStream is null || string.IsNullOrWhiteSpace(bannerFileName))
            return DefaultBannerPath;

        return await SaveFileAsync(bannerStream, bannerFileName, "uploads/homework-banners");
    }

    private (Stream FileStream, string FileName) OpenStoredFile(string? storedPath, string notFoundMessage)
    {
        if (string.IsNullOrEmpty(storedPath))
            throw new FileNotFoundException(notFoundMessage);

        var absolutePath = ResolveAbsolutePath(storedPath);

        if (!File.Exists(absolutePath))
            throw new FileNotFoundException(notFoundMessage);

        var fileName = Path.GetFileName(absolutePath);
        var stream = new FileStream(absolutePath, FileMode.Open, FileAccess.Read);

        return (stream, fileName);
    }

    private void DeletePhysicalFile(string? storedPath)
    {
        if (string.IsNullOrEmpty(storedPath) || storedPath == DefaultBannerPath)
            return;

        var absolutePath = ResolveAbsolutePath(storedPath);

        if (File.Exists(absolutePath))
            File.Delete(absolutePath);
    }

    private string ResolveStoragePath(string relativeFolder)
    {
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        return Path.Combine(webRoot, relativeFolder.Replace('/', Path.DirectorySeparatorChar));
    }

    private string ResolveAbsolutePath(string storedPath)
    {
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var normalized = storedPath.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);

        var combined = Path.Combine(webRoot, normalized);

        if (File.Exists(combined))
            return combined;

        return storedPath;
    }

    public async Task<Page<HomeworkModel>> GetHomeworksForStudentAsync(Guid studentId, int skip = 0, int take = 15, bool? pendingOnly = null)
    {
        take = Math.Clamp(take, 0, _pagination.MaxPageSize);
        if (take == 0) return new Page<HomeworkModel>();

        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (student.GroupId is null)
            return new Page<HomeworkModel>();

        var query = _context.Homeworks
            .Include(homework => homework.Submissions.Where(submission => submission.StudentId == studentId))
            .AsNoTracking()
            .Where(homework => homework.GroupId == student.GroupId);

        if (pendingOnly == true)
        {
            query = query.Where(homework =>
                !homework.Submissions.Any(submission => submission.StudentId == studentId) ||
                homework.Submissions.Any(submission => submission.StudentId == studentId && submission.Status == SubmissionStatus.Rejected));
        }

        var count = await query.CountAsync();

        var items = await query
            .OrderByDescending(homework => homework.Deadline)
            .Skip(skip)
            .Take(take)
            .Select(homework => homework.MapToModelWithStudent(studentId))
            .ToArrayAsync();

        return new Page<HomeworkModel> { Count = count, Items = items };
    }

    public async Task<HomeworkSubmissionModel?> GetMySubmissionAsync(Guid studentId, Guid homeworkId)
    {
        return await _context.HomeworkSubmissions
            .Include(submission => submission.GradedByTeacher)
            .AsNoTracking()
            .Where(submission => submission.HomeworkId == homeworkId && submission.StudentId == studentId)
            .Select(submission => submission.MapToModel())
            .FirstOrDefaultAsync();
    }
    private static DateTime ToUtc(DateTime dateTime)
    {
        if (dateTime.TimeOfDay == TimeSpan.Zero)
        {
            dateTime = dateTime.Date.AddDays(1).AddSeconds(-1);
        }

        return dateTime.Kind switch
        {
            DateTimeKind.Utc => dateTime,
            DateTimeKind.Local => dateTime.ToUniversalTime(),
            _ => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
        };
    }
}
