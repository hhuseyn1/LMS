using LMS.Application.Helpers;
using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class HomeworkSubmissionExtensions
{
    public static HomeworkSubmissionModel MapToModel(this HomeworkSubmission submission)
    {
        return new HomeworkSubmissionModel
        {
            Id = submission.Id,
            HomeworkId = submission.HomeworkId,
            HomeworkTitle = submission.Homework?.Title,

            StudentId = submission.StudentId,
            StudentName = submission.Student?.Name,
            StudentSurname = submission.Student?.Surname,

            HasFile = !string.IsNullOrEmpty(submission.File),
            FileName = GetFileName(submission.File),
            Note = submission.Note,

            Status = submission.Status,

            Point = submission.Point,
            TeacherNote = submission.TeacherNote,
            GradedAt = BakuTimeConverter.ToBaku(submission.GradedAt),
            GradedByTeacherId = submission.GradedByTeacherId,
            GradedByTeacherName = submission.GradedByTeacher is not null
                ? $"{submission.GradedByTeacher.Name} {submission.GradedByTeacher.Surname}".Trim()
                : null,

            RejectionReason = submission.RejectionReason,
            RejectedAt = BakuTimeConverter.ToBaku(submission.RejectedAt),

            Created = BakuTimeConverter.ToBaku(submission.Created),
            Modified = BakuTimeConverter.ToBaku(submission.Modified),
        };
    }

    private static string? GetFileName(string? filePath)
    {
        if (string.IsNullOrEmpty(filePath))
            return null;

        var fileName = Path.GetFileName(filePath.TrimEnd('/'));

        var underscoreIndex = fileName.IndexOf('_');
        if (underscoreIndex > 0 && Guid.TryParse(fileName[..underscoreIndex], out _))
        {
            return fileName[(underscoreIndex + 1)..];
        }

        return fileName;
    }
}
