namespace LMS.Domain.Entities;

public class Course : BaseEntity
{
    public Course()
    {
        Name = null!;
        Groups = [];
        TrackCourses = [];
    }

    public Course(string name) : this()
    {
        Name = name;
        Created = DateTime.UtcNow;
    }

    public Guid Id { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    // Cohorts (Groups) delivering this course. Exams roll up to a course via Group.CourseId.
    public ICollection<Group> Groups { get; set; }
    public ICollection<TrackCourse> TrackCourses { get; set; }
}
