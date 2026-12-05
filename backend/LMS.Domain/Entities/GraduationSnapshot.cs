namespace LMS.Domain.Entities;

public class GraduationSnapshot : BaseEntity
{
    public Guid Id { get; set; }

    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public Guid TrackId { get; set; }

    public DateTime GraduatedAt { get; set; }

    public ICollection<GraduationSnapshotCourse> Courses { get; set; } = [];
}
