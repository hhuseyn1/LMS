using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class HomeworkExtensions
{
    public static HomeworkModel MapToModel(this Homework homework)
    {
        return MapToModelInternal(homework, null);
    }

    public static HomeworkModel MapToModelWithStudent(this Homework homework, Guid studentId)
    {
        return MapToModelInternal(homework, studentId);
    }

    private static HomeworkModel MapToModelInternal(Homework homework, Guid? studentId)
    {
        var submissions = homework.Submissions?.ToList() ?? [];

        HomeworkSubmission? mySubmission = null;
        if (studentId.HasValue)
        {
            mySubmission = submissions.FirstOrDefault(submission => submission.StudentId == studentId.Value);
        }

        return new HomeworkModel
        {
            Id = homework.Id,
            Title = homework.Title,
            Comment = homework.Comment,
            Deadline = homework.Deadline,
            File = homework.File,
            FileName = GetFileName(homework.File),
            Banner = homework.Banner,

            GroupId = homework.GroupId,
            GroupName = homework.Group?.Name,

            LessonId = homework.LessonId,
            LessonDate = homework.Lesson?.Date,

            CreatedByTeacherId = homework.CreatedByTeacherId,
            CreatedByTeacherName = homework.CreatedByTeacher is not null
                ? $"{homework.CreatedByTeacher.Name} {homework.CreatedByTeacher.Surname}".Trim()
                : null,

            Created = homework.Created,

            TotalSubmissions = submissions.Count,
            GradedSubmissions = submissions.Count(submission => submission.Status == SubmissionStatus.Graded),
            PendingSubmissions = submissions.Count(submission => submission.Status == SubmissionStatus.Pending),
            RejectedSubmissions = submissions.Count(submission => submission.Status == SubmissionStatus.Rejected),

            IsSubmitted = mySubmission is not null,
            MySubmissionStatus = mySubmission?.Status,
            MyGrade = mySubmission?.Point
        };
    }

    public static HomeworkDetailModel MapToDetailModel(this Homework homework)
    {
        return new HomeworkDetailModel
        {
            Id = homework.Id,
            Title = homework.Title,
            Comment = homework.Comment,
            Deadline = homework.Deadline,
            File = homework.File,
            FileName = GetFileName(homework.File),
            Banner = homework.Banner,

            GroupId = homework.GroupId,
            GroupName = homework.Group?.Name,

            LessonId = homework.LessonId,
            LessonDate = homework.Lesson?.Date,
            LessonStartTime = homework.Lesson?.StartTime,

            CreatedByTeacherId = homework.CreatedByTeacherId,
            CreatedByTeacherName = homework.CreatedByTeacher is not null
                ? $"{homework.CreatedByTeacher.Name} {homework.CreatedByTeacher.Surname}".Trim()
                : null,

            Created = homework.Created,
            Modified = homework.Modified,

            TotalStudentsInGroup = homework.Group?.Students?.Count ?? 0,

            Submissions = homework.Submissions?
                .Select(submission => submission.MapToModel())
                .OrderByDescending(submission => submission.Created)
                .ToList() ?? []
        };
    }

    private static string? GetFileName(string? filePath)
    {
        if (string.IsNullOrEmpty(filePath))
            return null;

        var fileName = Path.GetFileName(filePath);

        var underscoreIndex = fileName.IndexOf('_');
        if (underscoreIndex > 0 && Guid.TryParse(fileName[..underscoreIndex], out _))
        {
            return fileName[(underscoreIndex + 1)..];
        }

        return fileName;
    }
}