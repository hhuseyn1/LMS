namespace LMS.Domain.Entities;

public class GroupScheduleRule : BaseEntity
{
    public Guid Id { get; set; }

    public Guid GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }   
    public TimeSpan StartTime { get; set; }      
    public TimeSpan Duration { get; set; }      

    public int RoomId { get; set; }
    public Room Room { get; set; } = null!; 

    public Guid MainTeacherId { get; set; }
    public Teacher MainTeacher { get; set; } = null!;

    public DateOnly ValidFrom { get; set; }     
    public DateOnly ValidTo { get; set; }    

    public ICollection<Lesson> Lessons { get; set; } = [];
}