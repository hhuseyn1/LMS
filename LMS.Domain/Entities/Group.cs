namespace LMS.Domain.Entities;

public class Group : BaseEntity
{
    public Group(string name)
    {
        Name = name;
        Students = [];
        Teachers = [];
        Homeworks = [];
        Created = DateTime.UtcNow;
    }
    private Group() { }

    public Guid Id { get; set; }
    public string Name { get; set; } = null!;

    public ICollection<Student> Students { get; set; } = [];
    public ICollection<Teacher> Teachers { get; set; } = [];  
    public ICollection<Homework> Homeworks { get; set; } = [];
    public ICollection<GroupScheduleRule> ScheduleRules { get; set; } = [];
    public ICollection<Lesson> Lessons { get; set; } = [];
}