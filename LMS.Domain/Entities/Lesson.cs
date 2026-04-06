namespace LMS.Domain.Entities;

public class Lesson : BaseEntity
{
    public Guid Id { get; set; }

    public Guid GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public DateOnly Date { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan Duration { get; set; }

    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;

    public Guid MainTeacherId { get; set; }
    public Teacher MainTeacher { get; set; } = null!;

    public Guid? SubstituteTeacherId { get; set; }
    public Teacher? SubstituteTeacher { get; set; }

    public Guid? ScheduleRuleId { get; set; }        
    public GroupScheduleRule? ScheduleRule { get; set; }

    public bool IsCancelled { get; set; }
    public string? Note { get; set; }

    public string? Topic { get; set; }

    public ICollection<LessonAttendance> Attendances { get; set; } = [];
}