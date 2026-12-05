using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

public class GradeAudit : BaseEntity
{
    public GradeAudit()
    {
    }

    public GradeAudit(GradeAuditKind kind, Guid targetId, Guid studentId, Guid? changedById, int? oldValue, int? newValue, string? reason)
    {
        Id = Guid.NewGuid();
        Kind = kind;
        TargetId = targetId;
        StudentId = studentId;
        ChangedById = changedById;
        OldValue = oldValue;
        NewValue = newValue;
        Reason = reason;
        Created = DateTime.UtcNow;
    }

    public Guid Id { get; set; }
    public GradeAuditKind Kind { get; set; }

    /// <summary>The submission (homework, exam) or lesson the grade belongs to.</summary>
    public Guid TargetId { get; set; }
    public Guid StudentId { get; set; }
    public Guid? ChangedById { get; set; }
    public int? OldValue { get; set; }
    public int? NewValue { get; set; }
    public string? Reason { get; set; }
}
