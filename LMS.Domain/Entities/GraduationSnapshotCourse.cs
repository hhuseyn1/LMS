namespace LMS.Domain.Entities;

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
