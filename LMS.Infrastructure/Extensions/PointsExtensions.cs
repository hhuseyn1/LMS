using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Infrastructure.Context;

namespace LMS.Infrastructure.Extensions;

public static class PointsExtensions
{
    /// <summary>
    /// Points from an exam count once: the latest graded attempt of each exam, so a retake replaces
    /// the earlier grade instead of adding to it.
    /// </summary>
    public static IQueryable<ExamSubmission> CountedForPoints(this IQueryable<ExamSubmission> source, ApplicationDbContext context) =>
        source.Where(submission => submission.Grade != null
            && !context.ExamSubmissions.Any(other =>
                other.ExamId == submission.ExamId
                && other.StudentId == submission.StudentId
                && other.AttemptNumber > submission.AttemptNumber
                && other.Grade != null));

    public static void RecordGradeChange(
        this ApplicationDbContext context,
        GradeAuditKind kind,
        Guid targetId,
        Guid studentId,
        Guid? changedById,
        int? oldValue,
        int? newValue,
        string? reason = null)
    {
        if (oldValue == newValue)
            return;

        context.GradeAudits.Add(new GradeAudit(kind, targetId, studentId, changedById, oldValue, newValue, reason));
    }
}
