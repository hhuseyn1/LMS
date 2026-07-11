namespace LMS.Domain.Entities;

/// <summary>
/// One completed course captured inside a <see cref="GraduationSnapshot"/>.
/// <see cref="CourseName"/> is denormalized on purpose: if the course is later renamed or
/// deleted, the graduation record must still show what it was called at graduation time —
/// so there is intentionally no foreign key to Course.
/// </summary>
public class GraduationSnapshotCourse : BaseEntity
{
    public Guid Id { get; set; }

    public Guid GraduationSnapshotId { get; set; }
    public GraduationSnapshot GraduationSnapshot { get; set; } = null!;

    public Guid CourseId { get; set; }
    public string CourseName { get; set; } = null!;

    public int Grade { get; set; }
    public DateTime GradedAt { get; set; }
}
