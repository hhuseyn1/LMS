namespace LMS.Domain.Entities;

public class Track : BaseEntity
{
    public Track()
    {
        Name = null!;
        Courses = [];
    }

    public Track(string name) : this()
    {
        Name = name;
        Created = DateTime.UtcNow;
    }

    public Guid Id { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    // The ordered sequence of courses that make up this track.
    public ICollection<TrackCourse> Courses { get; set; }
}
