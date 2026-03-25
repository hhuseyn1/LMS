namespace LMS.Admin.Models;

public sealed record DaySelection(DayOfWeek Day)
{
    public bool Selected { get; set; }
}
