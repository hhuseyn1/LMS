namespace LMS.Domain.Entities;

/// <summary>
/// Links a <see cref="Student"/> to a <see cref="Track"/> they are progressing through.
/// Per-course status is never stored here — it is derived on read from the student's
/// exam results. <see cref="CompletedAt"/> is stamped when every course in the track is
/// completed (track-level graduation), distinct from the student-wide GraduatedAt flag.
/// </summary>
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
