using LMS.Application.Helpers;
using LMS.Application.Constants;
using LMS.Application.Interfaces;
using LMS.Application.Models.Requests;
using LMS.Application.Services;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class HomeworkService(
    ApplicationDbContext context,
    IFileStorageService fileStorage) : IHomeworkService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IFileStorageService _fileStorage = fileStorage;

    public async Task<Page<HomeworkModel>> GetHomeworksAsync(int skip = 0, int take = 15, Guid? groupId = null, Guid? lessonId = null, bool? activeOnly = null)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);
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
            query = query.Where(homework => homework.Deadline > DateTime.UtcNow);

        var count = await query.CountAsync();

        var items = await query
            .OrderByDescending(homework => homework.Created)
            .Skip(skip)
            .Take(take)
            .Select(homework => homework.MapToModel())
            .ToArrayAsync();

        return new Page<HomeworkModel> { Count = count, Items = items };
    }

    public async Task<HomeworkDetailModel> GetHomeworkByIdAsync(Guid homeworkId, Guid userId, Roles role)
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

        await EnsureHomeworkAccessAsync(homework.GroupId, userId, role);

        return homework.MapToDetailModel();
    }

    public async Task<Page<HomeworkModel>> GetHomeworksByGroupAsync(Guid groupId, Guid userId, Roles role, int skip = 0, int take = 15, bool? activeOnly = null)
    {
        await EnsureHomeworkAccessAsync(groupId, userId, role);

        return await GetHomeworksAsync(skip, take, groupId: groupId, activeOnly: activeOnly);
    }

    public async Task<Page<HomeworkModel>> GetHomeworksForTeacherAsync(Guid teacherId, int skip = 0, int take = 15, Guid? groupId = null, bool? activeOnly = null)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);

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
            query = query.Where(homework => homework.Deadline > DateTime.UtcNow);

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
            var lesson = await _context.Lessons
                .AsNoTracking()
                .FirstOrDefaultAsync(lesson => lesson.Id == request.LessonId.Value)
                ?? throw new LessonNotFoundException(request.LessonId.Value);

            if (lesson.GroupId != request.GroupId!.Value)
                throw new ParameterValidationException(nameof(request.LessonId), "Lesson does not belong to this group.");
        }

        var teacherExists = await _context.Teachers.AnyAsync(teacher => teacher.Id == teacherId);
        if (!teacherExists)
            throw new TeacherNotFoundException(teacherId);

        FileValidationHelper.ValidateAttachment(request.FileName, request.FileLength);

        var filePath = await _fileStorage.SaveAsync(request.File!, "uploads/homeworks", request.FileName!);
        var bannerPath = await SaveBannerAsync(request.Banner, request.BannerFileName);

        var homework = new Homework(
            title: request.Title!,
            comment: request.Comment,
            deadline: ToUtc(DeadlineHelper.ToEndOfDay(request.Deadline!.Value)),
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

    public async Task UpdateHomeworkAsync(Guid homeworkId, UpdateHomeworkRequest request, Guid currentUserId)
    {
        var homework = await _context.Homeworks.FirstOrDefaultAsync(homework => homework.Id == homeworkId)
            ?? throw new HomeworkNotFoundException(homeworkId);

        var isTeacher = await _context.Teachers.AnyAsync(t => t.Id == currentUserId);
        if (isTeacher && homework.CreatedByTeacherId != currentUserId)
            throw new ForbiddenException();

        if (!string.IsNullOrWhiteSpace(request.Title))
            homework.Title = request.Title;

        if (request.Comment is not null)
            homework.Comment = request.Comment;

        if (request.Deadline.HasValue)
            homework.Deadline = ToUtc(DeadlineHelper.ToEndOfDay(request.Deadline.Value));

        if (request.LessonId.HasValue)
            homework.LessonId = request.LessonId.Value;

        if (request.File is not null)
        {
            FileValidationHelper.ValidateAttachment(request.FileName, request.FileLength);
            DeletePhysicalFile(homework.File);
            homework.File = await _fileStorage.SaveAsync(request.File, "uploads/homeworks", request.FileName!);
        }

        if (request.Banner is not null)
        {
            DeletePhysicalFile(homework.Banner);
            homework.Banner = await SaveBannerAsync(request.Banner, request.BannerFileName);
        }

        homework.Modified = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteHomeworkAsync(Guid homeworkId, Guid currentUserId)
    {
        var homework = await _context.Homeworks
            .Include(homework => homework.Submissions)
            .FirstOrDefaultAsync(homework => homework.Id == homeworkId)
            ?? throw new HomeworkNotFoundException(homeworkId);

        var isTeacher = await _context.Teachers.AnyAsync(t => t.Id == currentUserId);
        if (isTeacher && homework.CreatedByTeacherId != currentUserId)
            throw new ForbiddenException();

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
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);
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

        // Deadline applies to ALL submit paths (new submission and resubmission).
        if (DateTime.UtcNow > homework.Deadline)
            throw new ParameterValidationException("Deadline has passed");

        var existingSubmission = await _context.HomeworkSubmissions
            .FirstOrDefaultAsync(submission => submission.HomeworkId == homeworkId && submission.StudentId == studentId);

        if (existingSubmission is not null)
        {
            // Only a Rejected submission may be replaced. Pending/Graded are final here.
            if (existingSubmission.Status != SubmissionStatus.Rejected)
                throw new ParameterValidationException(
                    "Cannot resubmit a homework that has already been submitted or graded.");

            if (request.File is null)
                throw new ParameterValidationException(nameof(request.File));

            FileValidationHelper.ValidateAttachment(request.FileName, request.FileLength);

            DeletePhysicalFile(existingSubmission.File);

            existingSubmission.File = await _fileStorage.SaveAsync(request.File, "uploads/submissions", request.FileName!);
            existingSubmission.Note = request.Note;
            existingSubmission.Status = SubmissionStatus.Pending;
            existingSubmission.Point = null;
            existingSubmission.TeacherNote = null;
            existingSubmission.GradedAt = null;
            existingSubmission.GradedByTeacherId = null;
            existingSubmission.RejectionReason = null;
            existingSubmission.RejectedAt = null;
            existingSubmission.Modified = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return existingSubmission.Id;
        }

        if (request.File is null)
            throw new ParameterValidationException(nameof(request.File));

        FileValidationHelper.ValidateAttachment(request.FileName, request.FileLength);

        var filePath = await _fileStorage.SaveAsync(request.File, "uploads/submissions", request.FileName!);

        var submission = new HomeworkSubmission(homeworkId, studentId, filePath, request.Note);
        _context.HomeworkSubmissions.Add(submission);
        await _context.SaveChangesAsync();

        return submission.Id;
    }

    public async Task GradeSubmissionAsync(Guid submissionId, GradeSubmissionRequest request, Guid teacherId)
    {
        var submission = await _context.HomeworkSubmissions
            .Include(s => s.Homework)
            .FirstOrDefaultAsync(submission => submission.Id == submissionId)
            ?? throw new HomeworkSubmissionNotFoundException(submissionId);

        await EnforceTeacherGroupAccessAsync(teacherId, submission.Homework!.GroupId);

        submission.Point = request.Point!.Value;
        submission.TeacherNote = request.Note;
        submission.Status = SubmissionStatus.Graded;
        submission.GradedAt = DateTime.UtcNow;
        submission.GradedByTeacherId = teacherId;
        submission.Modified = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }

    public async Task RejectSubmissionAsync(Guid submissionId, RejectSubmissionRequest request, Guid teacherId)
    {
        var submission = await _context.HomeworkSubmissions
            .Include(s => s.Homework)
            .FirstOrDefaultAsync(submission => submission.Id == submissionId)
            ?? throw new HomeworkSubmissionNotFoundException(submissionId);

        await EnforceTeacherGroupAccessAsync(teacherId, submission.Homework!.GroupId);

        submission.Status = SubmissionStatus.Rejected;
        submission.RejectionReason = request.Reason;
        submission.RejectedAt = DateTime.UtcNow;
        submission.Point = null;
        submission.TeacherNote = null;
        submission.GradedAt = null;
        submission.GradedByTeacherId = null;
        submission.Modified = DateTime.UtcNow;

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

    public async Task<(Stream FileStream, string FileName)> DownloadHomeworkFileAsync(Guid homeworkId, Guid userId, Roles role)
    {
        var homework = await _context.Homeworks.FirstOrDefaultAsync(homework => homework.Id == homeworkId)
            ?? throw new HomeworkNotFoundException(homeworkId);

        await EnsureHomeworkAccessAsync(homework.GroupId, userId, role);

        return OpenStoredFile(homework.File, "Homework file not found");
    }

    public async Task<(Stream FileStream, string FileName)> DownloadSubmissionFileAsync(Guid submissionId, Guid userId, Roles role)
    {
        var submission = await _context.HomeworkSubmissions
            .Include(submission => submission.Homework)
            .FirstOrDefaultAsync(submission => submission.Id == submissionId)
            ?? throw new HomeworkSubmissionNotFoundException(submissionId);

        await EnsureHomeworkAccessAsync(submission.Homework!.GroupId, userId, role);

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

    private async Task<string> SaveBannerAsync(Stream? bannerStream, string? bannerFileName)
    {
        if (bannerStream is null || string.IsNullOrWhiteSpace(bannerFileName))
            return _fileStorage.DefaultHomeworkBannerPath;

        return await _fileStorage.SaveAsync(bannerStream, "uploads/homework-banners", bannerFileName);
    }

    private (Stream FileStream, string FileName) OpenStoredFile(string? storedPath, string notFoundMessage)
    {
        if (string.IsNullOrEmpty(storedPath))
            throw new FileNotFoundException(notFoundMessage);

        if (!_fileStorage.Exists(storedPath))
            throw new FileNotFoundException(notFoundMessage);

        var fileName = Path.GetFileName(storedPath.Replace('\\', '/').TrimEnd('/'));
        var stream = _fileStorage.OpenRead(storedPath);

        return (stream, fileName);
    }

    private void DeletePhysicalFile(string? storedPath)
    {
        if (string.IsNullOrEmpty(storedPath) || storedPath == _fileStorage.DefaultHomeworkBannerPath)
            return;

        _fileStorage.Delete(storedPath);
    }

    private async Task EnsureHomeworkAccessAsync(Guid groupId, Guid userId, Roles role)
    {
        switch (role)
        {
            case Roles.Admin:
            case Roles.Manager:
                return;
            case Roles.Teacher:
                var teacherOk = await _context.Groups.AnyAsync(
                    g => g.Id == groupId && g.Teachers.Any(t => t.Id == userId));
                if (!teacherOk)
                    throw new ForbiddenException();
                return;
            case Roles.Student:
                var student = await _context.Students.AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Id == userId);
                if (student?.GroupId != groupId)
                    throw new ForbiddenException();
                return;
            default:
                throw new ForbiddenException();
        }
    }

    private async Task EnforceTeacherGroupAccessAsync(Guid userId, Guid groupId)
    {
        var isTeacher = await _context.Teachers.AnyAsync(t => t.Id == userId);
        if (!isTeacher)
            return;

        var inGroup = await _context.Groups
            .Where(g => g.Id == groupId)
            .SelectMany(g => g.Teachers)
            .AnyAsync(t => t.Id == userId);

        if (!inGroup)
            throw new ForbiddenException();
    }

    public async Task<Page<HomeworkModel>> GetHomeworksForStudentAsync(Guid studentId, int skip = 0, int take = 15, bool? pendingOnly = null)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);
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
        return dateTime.Kind switch
        {
            DateTimeKind.Utc => dateTime,
            DateTimeKind.Local => dateTime.ToUniversalTime(),
            _ => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
        };
    }
}
