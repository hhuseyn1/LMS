using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class HomeworkService(ApplicationDbContext context) : IHomeworkService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<Page<HomeworkModel>> GetHomeworksAsync(int skip = 0, int take = 15, Guid? groupId = null, Guid? lessonId = null, bool? activeOnly = null)
    {
        take = Math.Clamp(take, 0, 30);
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
        take = Math.Clamp(take, 0, 30);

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
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ParameterValidationException(nameof(request.Title));

        if (request.File is null)
            throw new ParameterValidationException(nameof(request.File));

        if (!request.Deadline.HasValue)
            throw new ParameterValidationException(nameof(request.Deadline));

        if (!request.GroupId.HasValue)
            throw new ParameterValidationException(nameof(request.GroupId));

        var groupExists = await _context.Groups.AnyAsync(group => group.Id == request.GroupId.Value);
        if (!groupExists)
            throw new GroupNotFoundException(request.GroupId.Value);

        if (request.LessonId.HasValue)
        {
            var lessonExists = await _context.Lessons.AnyAsync(lesson => lesson.Id == request.LessonId.Value);
            if (!lessonExists)
                throw new LessonNotFoundException(request.LessonId.Value);
        }

        var teacherExists = await _context.Teachers.AnyAsync(teacher => teacher.Id == teacherId);
        if (!teacherExists)
            throw new TeacherNotFoundException(teacherId);

        var filePath = await SaveFileAsync(request.File, "uploads/homeworks");


        var homework = new Homework(
            title: request.Title,
            comment: request.Comment,
            deadline: ToUtc(request.Deadline.Value),
            file: filePath,
            groupId: request.GroupId.Value,
            lessonId: request.LessonId,
            createdByTeacherId: teacherId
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
            if (!string.IsNullOrEmpty(homework.File) && File.Exists(homework.File))
                File.Delete(homework.File);

            homework.File = await SaveFileAsync(request.File, "uploads/homeworks");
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

        if (!string.IsNullOrEmpty(homework.File) && File.Exists(homework.File))
            File.Delete(homework.File);

        foreach (var submission in homework.Submissions)
        {
            if (!string.IsNullOrEmpty(submission.File) && File.Exists(submission.File))
                File.Delete(submission.File);
        }

        _context.Homeworks.Remove(homework);
        await _context.SaveChangesAsync();
    }

    public async Task<Page<HomeworkSubmissionModel>> GetSubmissionsAsync(Guid homeworkId, int skip = 0, int take = 15, SubmissionStatus? status = null)
    {
        take = Math.Clamp(take, 0, 30);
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

                if (!string.IsNullOrEmpty(existingSubmission.File) && File.Exists(existingSubmission.File))
                    File.Delete(existingSubmission.File);

                existingSubmission.File = await SaveFileAsync(request.File, "uploads/submissions");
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

        var filePath = await SaveFileAsync(request.File, "uploads/submissions");

        var submission = new HomeworkSubmission(homeworkId, studentId, filePath, request.Note);
        _context.HomeworkSubmissions.Add(submission);
        await _context.SaveChangesAsync();

        return submission.Id;
    }

    public async Task GradeSubmissionAsync(Guid submissionId, GradeSubmissionRequest request, Guid teacherId)
    {
        if (!request.Point.HasValue)
            throw new ParameterValidationException(nameof(request.Point));

        if (request.Point < 1 || request.Point > 12)
            throw new ParameterValidationException("Point must be between 1 and 12");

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

        if (!string.IsNullOrEmpty(submission.File) && File.Exists(submission.File))
            File.Delete(submission.File);

        _context.HomeworkSubmissions.Remove(submission);
        await _context.SaveChangesAsync();
    }

    public async Task<(Stream FileStream, string FileName)> DownloadHomeworkFileAsync(Guid homeworkId)
    {
        var homework = await _context.Homeworks.FirstOrDefaultAsync(homework => homework.Id == homeworkId)
            ?? throw new HomeworkNotFoundException(homeworkId);

        if (string.IsNullOrEmpty(homework.File) || !File.Exists(homework.File))
            throw new FileNotFoundException("Homework file not found");

        var fileName = Path.GetFileName(homework.File);
        var stream = new FileStream(homework.File, FileMode.Open, FileAccess.Read);

        return (stream, fileName);
    }

    public async Task<(Stream FileStream, string FileName)> DownloadSubmissionFileAsync(Guid submissionId)
    {
        var submission = await _context.HomeworkSubmissions.FirstOrDefaultAsync(submission => submission.Id == submissionId)
            ?? throw new HomeworkSubmissionNotFoundException(submissionId);

        if (string.IsNullOrEmpty(submission.File) || !File.Exists(submission.File))
            throw new FileNotFoundException("Submission file not found");

        var fileName = Path.GetFileName(submission.File);
        var stream = new FileStream(submission.File, FileMode.Open, FileAccess.Read);

        return (stream, fileName);
    }

    public async Task<(Stream FileStream, string FileName)> DownloadMySubmissionFileAsync(Guid studentId, Guid homeworkId)
    {
        var submission = await _context.HomeworkSubmissions
            .AsNoTracking()
            .FirstOrDefaultAsync(submission => submission.HomeworkId == homeworkId && submission.StudentId == studentId)
            ?? throw new HomeworkSubmissionNotFoundException(homeworkId);

        if (string.IsNullOrEmpty(submission.File) || !File.Exists(submission.File))
            throw new FileNotFoundException("Submission file not found");

        var fileName = Path.GetFileName(submission.File);
        var stream = new FileStream(submission.File, FileMode.Open, FileAccess.Read);

        return (stream, fileName);
    }

    private static async Task<string> SaveFileAsync(IFormFile file, string folder)
    {
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
        var fullPath = Path.Combine(folder, fileName);

        using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return fullPath.Replace("\\", "/");
    }

    public async Task<Page<HomeworkModel>> GetHomeworksForStudentAsync(Guid studentId, int skip = 0, int take = 15, bool? pendingOnly = null)
    {
        take = Math.Clamp(take, 0, 30);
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