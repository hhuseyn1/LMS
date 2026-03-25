using LMS.Domain.Enums;

namespace LMS.Domain.Models;

public class HomeworkSubmissionModel
{
    public Guid Id { get; set; }
    public Guid HomeworkId { get; set; }
    public string? HomeworkTitle { get; set; }
    public Guid StudentId { get; set; }
    public string? StudentName { get; set; }
    public string? StudentSurname { get; set; }
    public string StudentFullName => $"{StudentName} {StudentSurname}".Trim();
    public string File { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public string? Note { get; set; }
    public SubmissionStatus Status { get; set; }
    public string StatusText => Status switch
    {
        SubmissionStatus.Pending => "Gözləyir",
        SubmissionStatus.Graded => "Qiymətləndirilib",
        SubmissionStatus.Rejected => "Rədd edilib",
        _ => "Naməlum"
    };
    public int? Point { get; set; }
    public string? TeacherNote { get; set; }
    public DateTime? GradedAt { get; set; }
    public Guid? GradedByTeacherId { get; set; }
    public string? GradedByTeacherName { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? RejectedAt { get; set; }
    public DateTime Created { get; set; }
    public DateTime? Modified { get; set; }
}