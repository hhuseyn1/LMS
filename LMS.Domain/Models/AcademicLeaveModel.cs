namespace LMS.Domain.Models;

public class AcademicLeaveModel
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive => EndDate == null || EndDate >= DateOnly.FromDateTime(DateTime.UtcNow);
}
