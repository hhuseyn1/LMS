using LMS.Domain.Enums;

namespace LMS.Domain.Models;

public class HomeworkDetailModel
{
    public Guid Id { get; set; }
    public string? Title { get; set; }
    public string? Comment { get; set; }
    public DateTime Deadline { get; set; }
    public string? File { get; set; }
    public string? FileName { get; set; }
    public string? Banner { get; set; }
    public Guid GroupId { get; set; }
    public string? GroupName { get; set; }
    public Guid? LessonId { get; set; }
    public DateOnly? LessonDate { get; set; }
    public TimeSpan? LessonStartTime { get; set; }
    public Guid CreatedByTeacherId { get; set; }
    public string? CreatedByTeacherName { get; set; }
    public DateTime Created { get; set; }
    public DateTime? Modified { get; set; }
    public bool IsExpired => DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours) > Deadline;
    public List<HomeworkSubmissionModel> Submissions { get; set; } = [];
    public int TotalStudentsInGroup { get; set; }
    public int TotalSubmissions => Submissions.Count;
    public int GradedSubmissions => Submissions.Count(submission => submission.Status == SubmissionStatus.Graded);
    public int PendingSubmissions => Submissions.Count(submission => submission.Status == SubmissionStatus.Pending);
    public int RejectedSubmissions => Submissions.Count(submission => submission.Status == SubmissionStatus.Rejected);
    public double? AverageGrade => Submissions.Where(submission => submission.Point.HasValue).Select(submission => submission.Point!.Value).DefaultIfEmpty().Average();
}