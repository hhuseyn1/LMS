namespace LMS.Domain.Entities;

/// <summary>
/// Append-only audit log of which <see cref="Group"/> a <see cref="Student"/> has belonged to
/// over time. A row is opened (<see cref="LeftAt"/> null) when a student joins a group and closed
/// when they leave it. There is at most one open row per student at any time. No soft-delete —
/// rows are never removed. If a group is hard-deleted the <see cref="GroupId"/> is set to null so
/// the membership window is preserved even though the group reference is gone.
/// </summary>
public class StudentGroupHistory : BaseEntity
{
    public Guid Id { get; set; }

    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public Guid? GroupId { get; set; }
    public Group? Group { get; set; }

    public DateTime JoinedAt { get; set; }
    public DateTime? LeftAt { get; set; }
}
