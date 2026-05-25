namespace LMS.Domain.Entities;

public class StudentComment : BaseEntity
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public Guid TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;
    public string Content { get; set; } = null!;
}
