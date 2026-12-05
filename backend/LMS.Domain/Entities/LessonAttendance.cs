using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

public class LessonAttendance :  BaseEntity
{
    public LessonAttendance()
    {
        Lesson = null!;
        Student = null!;
    }

    public Guid LessonId { get; set; }
    public Lesson Lesson { get; set; }

    public Guid StudentId { get; set; }
    public Student Student { get; set; }

    public AttendanceStatus Status { get; set; }
    public int? Mark { get; set; }
    public string? Note { get; set; }
}
