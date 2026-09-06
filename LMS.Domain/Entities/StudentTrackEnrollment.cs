namespace LMS.Domain.Entities;

public class StudentTrackEnrollment : BaseEntity
{
    public Guid Id { get; set; }

    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public Guid TrackId { get; set; }
    public Track Track { get; set; } = null!;

    public DateTime EnrolledAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
