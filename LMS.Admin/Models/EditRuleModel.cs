namespace LMS.Admin.Models;

public class EditRuleModel
{
    public DayOfWeek DayOfWeek { get; set; }
    public int RoomId { get; set; }
    public Guid MainTeacherId { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly ValidTo { get; set; }
}
