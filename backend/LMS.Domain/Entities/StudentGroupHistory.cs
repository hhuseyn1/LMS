namespace LMS.Domain.Entities;

public class StudentGroupHistory : BaseEntity
{
    public Guid Id { get; set; }

    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public Guid? GroupId { get; set; }
    public Group? Group { get; set; }

    public DateTime JoinedAt { get; set; }
    public DateTime? LeftAt { get; set; }
}
