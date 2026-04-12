using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class ExamExtensions
{
    public static ExamModel MapToModel(this Exam exam) => new()
    {
        Id = exam.Id,
        Title = exam.Title,
        GroupId = exam.GroupId,
        Deadline = exam.Deadline,
        HasProjectGuide = !string.IsNullOrEmpty(exam.ExamProjectGuidePath),
        Created = exam.Created
    };

    public static ExamSubmissionModel MapToModel(this ExamSubmission submission) => new()
    {
        Id = submission.Id,
        ExamId = submission.ExamId,
        StudentId = submission.StudentId,
        StudentFullName = submission.Student != null
            ? $"{submission.Student.Name} {submission.Student.Surname}"
            : null,
        SubmittedAt = submission.SubmittedAt,
        Grade = submission.Grade,
        TeacherNote = submission.TeacherNote,
        GradedAt = submission.GradedAt
    };
}
