namespace LMS.Domain.Entities;

/// <summary>
/// Permanent, immutable record created when a student graduates: exactly which track was
/// certified, when graduation happened, and (via <see cref="Courses"/>) which courses were
/// completed at what grade and on what date. Unlike the live-derived track progress, this
/// survives later regrades, course renames, or group deletions. One snapshot per student.
/// </summary>
public class GraduationSnapshot : BaseEntity
{
    public Guid Id { get; set; }

    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public Guid TrackId { get; set; }

    public DateTime GraduatedAt { get; set; }

    public ICollection<GraduationSnapshotCourse> Courses { get; set; } = [];
}
