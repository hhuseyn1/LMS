using LMS.Application.Helpers;
using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class ExamExtensions
{
    public static ExamModel MapToModel(this Exam exam)
    {
        var deadlineUtc = exam.Deadline;

        return new ExamModel
        {
            Id = exam.Id,
            Title = exam.Title,
            GroupId = exam.GroupId,
            Deadline = BakuTimeConverter.ToBaku(deadlineUtc),
            HasProjectGuide = !string.IsNullOrEmpty(exam.ExamProjectGuidePath),
            Created = BakuTimeConverter.ToBaku(exam.Created),
            IsPastDeadline = DateTime.UtcNow > deadlineUtc,
        };
    }

    public static ExamSubmissionModel MapToModel(this ExamSubmission submission)
    {
        return new ExamSubmissionModel
        {
            Id = submission.Id,
            ExamId = submission.ExamId,
            StudentId = submission.StudentId,
            AttemptNumber = submission.AttemptNumber,
            FileVersion = submission.FileVersion,
            StudentFullName = submission.Student != null
                ? $"{submission.Student.Name} {submission.Student.Surname}"
                : null,
            SubmittedAt = BakuTimeConverter.ToBaku(submission.SubmittedAt),
            Grade = submission.Grade,
            TeacherNote = submission.TeacherNote,
            GradedAt = BakuTimeConverter.ToBaku(submission.GradedAt),
        };
    }
}
