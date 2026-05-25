namespace LMS.Domain.Entities;

public class TeacherReview : BaseEntity
{
    public Guid Id { get; set; }
    public Guid TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public Guid LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;
    public int Stars { get; set; }
    public string? Comment { get; set; }
}
