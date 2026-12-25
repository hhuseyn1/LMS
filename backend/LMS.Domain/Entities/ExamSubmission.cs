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

    public ExamSubmission(Guid examId, Guid studentId, string filePath, int attemptNumber, string? note = null) : this()
    {
        ExamId = examId;
        StudentId = studentId;
        FilePath = filePath;
        AttemptNumber = attemptNumber;
        Note = note;
        SubmittedAt = DateTime.UtcNow;
        Created = DateTime.UtcNow;
    }

    public Guid Id { get; set; }
    public Guid ExamId { get; set; }
    public Guid StudentId { get; set; }

    public int AttemptNumber { get; set; }
    public string FilePath { get; set; }

    /// <summary>Goes up each time the student replaces the file, so a grade cannot land on a file the teacher has not seen.</summary>
    public int FileVersion { get; set; } = 1;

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
