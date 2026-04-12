namespace LMS.Domain.Entities;

public class Lesson : BaseEntity
{
    public Lesson()
    {
        Attendances = [];
        Group = null!;
        Room = null!;
        MainTeacher = null!;
        ScheduleRule = null!;
    }

    public Guid Id { get; set; }

    public Guid GroupId { get; set; }
    public Group Group { get; set; }

    public DateOnly Date { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan Duration { get; set; }

    public int RoomId { get; set; }
    public Room Room { get; set; }

    public Guid MainTeacherId { get; set; }
    public Teacher MainTeacher { get; set; }

    public Guid? SubstituteTeacherId { get; set; }
    public Teacher? SubstituteTeacher { get; set; }

    public Guid? ScheduleRuleId { get; set; }
    public GroupScheduleRule? ScheduleRule { get; set; }

    public bool IsCancelled { get; set; }
    public string? Note { get; set; }

    public string? Topic { get; set; }

    public ICollection<LessonAttendance> Attendances { get; set; }
}
