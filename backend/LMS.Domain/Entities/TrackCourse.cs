namespace LMS.Domain.Entities;

public class TrackCourse : BaseEntity
{
    public Guid Id { get; set; }

    public Guid TrackId { get; set; }
    public Track Track { get; set; } = null!;

    public Guid CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public int Order { get; set; }
}
