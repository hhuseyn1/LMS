using LMS.Domain.Enums;

namespace LMS.Domain.Models;

public class HomeworkModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Comment { get; set; }
    public DateTime Deadline { get; set; }
    public string File { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public string? Banner { get; set; }
    public Guid GroupId { get; set; }
    public string? GroupName { get; set; }
    public Guid? LessonId { get; set; }
    public DateOnly? LessonDate { get; set; }
    public Guid CreatedByTeacherId { get; set; }
    public string? CreatedByTeacherName { get; set; }
    public DateTime Created { get; set; }
    public int TotalSubmissions { get; set; }
    public int GradedSubmissions { get; set; }
    public int PendingSubmissions { get; set; }
    public int RejectedSubmissions { get; set; }
    public bool IsSubmitted { get; set; }
    public SubmissionStatus? MySubmissionStatus { get; set; }
    public int? MyGrade { get; set; }
    public bool IsExpired { get; set; }
}