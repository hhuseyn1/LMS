namespace LMS.Admin.Models;

public class ChangeFromDateModel
{
    public DateOnly EffectiveFrom { get; set; }
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? Duration { get; set; }
    public int RoomId { get; set; }
    public Guid? MainTeacherId { get; set; }
}
