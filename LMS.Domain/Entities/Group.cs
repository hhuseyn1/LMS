namespace LMS.Domain.Entities;

public class Group : BaseEntity
{
    public Group()
    {
        Students = [];
        Teachers = [];
        Homeworks = [];
        Exams = [];
        ScheduleRules = [];
        Lessons = [];
        Name = null!;
    }

    public Group(string name) : this()
    {
        Name = name;
        Created = DateTime.UtcNow;
    }

    public Guid Id { get; set; }
    public string Name { get; set; }
    public bool IsDefault { get; set; }
    public int MaxStudent { get; set; }
    public Guid? FacultyId { get; set; }
    public Guid? CourseId { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public Faculty? Faculty { get; set; }
    public Course? Course { get; set; }
    public ICollection<Student> Students { get; set; }
    public ICollection<Teacher> Teachers { get; set; }
    public ICollection<Homework> Homeworks { get; set; }
    public ICollection<Exam> Exams { get; set; }
    public ICollection<GroupScheduleRule> ScheduleRules { get; set; }
    public ICollection<Lesson> Lessons { get; set; }
}
