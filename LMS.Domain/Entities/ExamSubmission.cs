using LMS.Domain.Models;

namespace LMS.Domain.Entities;

public class ExamSubmission : BaseEntity
{
    public ExamSubmission()
    {
        Exam = null!;
        Student = null!;
        GradedByTeacher = null!;
        FilePath = null!;
    }

    public ExamSubmission(Guid examId, Guid studentId, string filePath, string? note = null) : this()
    {
        ExamId = examId;
        StudentId = studentId;
        FilePath = filePath;
        Note = note;
        SubmittedAt = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
        Created = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
    }

    public Guid Id { get; set; }
    public Guid ExamId { get; set; }
    public Guid StudentId { get; set; }
    public string FilePath { get; set; }
    public string? Note { get; set; }
    public DateTime SubmittedAt { get; set; }
    public int? Grade { get; set; }
    public string? TeacherNote { get; set; }
    public Guid? GradedByTeacherId { get; set; }
    public DateTime? GradedAt { get; set; }

    public Exam? Exam { get; set; }
    public Student? Student { get; set; }
    public Teacher? GradedByTeacher { get; set; }
}
