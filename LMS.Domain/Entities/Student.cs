using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

public class Student : User
{

    public Student(string name, string surname, string email, string password) : base(name, surname, email, password)
    {
        Role = Roles.Student;
        Group = null!;
        LessonAttendances = [];
        ExamSubmissions = [];
    }

    public Guid? GroupId { get; set; }
    public Group? Group { get; set; }

    public DateOnly? GroupEnrolledAt { get; set; }

    public DateTime? GraduatedAt { get; set; }

    public bool IsFrozen { get; set; }
    public bool IsOnAcademicLeave { get; set; }

    public ICollection<LessonAttendance> LessonAttendances { get; set; }
    public ICollection<ExamSubmission> ExamSubmissions { get; set; }
    public ICollection<PaymentSchedule> PaymentSchedules { get; set; } = [];
    public ICollection<AcademicLeave> AcademicLeaves { get; set; } = [];
}
