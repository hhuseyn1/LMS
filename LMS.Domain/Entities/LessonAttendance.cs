using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

public class LessonAttendance
{
    public Guid LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;

    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public AttendanceStatus Status { get; set; }
    public int? Mark { get; set; }
    public string? Note { get; set; }
}
