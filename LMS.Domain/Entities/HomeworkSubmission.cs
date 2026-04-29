using LMS.Domain.Enums;
using LMS.Domain.Models;

namespace LMS.Domain.Entities;

public class HomeworkSubmission : BaseEntity
{
    public HomeworkSubmission()
    {
        Homework = null!;
        Student = null!;
        GradedByTeacher = null!;
        File = null!;
    }

    public HomeworkSubmission(Guid homeworkId, Guid studentId, string file, string? note = null) : this()
    {
        HomeworkId = homeworkId;
        StudentId = studentId;
        File = file;
        Note = note;
        Status = SubmissionStatus.Pending;
        Created = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
    }

    public Guid Id { get; set; }
    public Guid HomeworkId { get; set; }
    public Guid StudentId { get; set; }
    public string File { get; set; }
    public string? Note { get; set; }
    public int? Point { get; set; }
    public string? TeacherNote { get; set; }
    public DateTime? GradedAt { get; set; }
    public Guid? GradedByTeacherId { get; set; }
    public SubmissionStatus Status { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? RejectedAt { get; set; }
    public DateTime? Modified { get; set; }

    public Homework? Homework { get; set; }
    public Student? Student { get; set; }
    public Teacher? GradedByTeacher { get; set; }
}
