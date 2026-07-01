namespace LMS.Domain.Entities;

/// <summary>
/// Ordered membership of a Course within a Track. <see cref="Order"/> is 1-based and
/// unique within a track; a course appears at most once per track.
/// </summary>
public class TrackCourse : BaseEntity
{
    public Guid Id { get; set; }

    public Guid TrackId { get; set; }
    public Track Track { get; set; } = null!;

    public Guid CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public int Order { get; set; }
}
