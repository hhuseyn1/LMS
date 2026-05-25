namespace LMS.Domain.Entities;

public class AcademicLeave : BaseEntity
{
    public AcademicLeave() { }

    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    public string? Reason { get; set; }

    public Guid CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;
}
