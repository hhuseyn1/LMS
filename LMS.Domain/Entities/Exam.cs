using LMS.Domain.Models;

namespace LMS.Domain.Entities;

public class Exam : BaseEntity
{
    public Exam()
    {
        Submissions = [];
        Group = null!;
        Title = null!;
    }

    public Exam(string title, Guid groupId, DateTime deadline, Guid createdByUserId) : this()
    {
        Title = title;
        GroupId = groupId;
        Deadline = deadline;
        CreatedByUserId = createdByUserId;
        Created = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
    }

    public Guid Id { get; set; }
    public string Title { get; set; }
    public Guid GroupId { get; set; }
    public DateTime Deadline { get; set; }
    public Guid CreatedByUserId { get; set; }
    public string? ExamProjectGuidePath { get; set; }
    public string? ExamProjectGuideOriginalFileName { get; set; }
    public string? ExamProjectGuideContentType { get; set; }

    public Group? Group { get; set; }
    public ICollection<ExamSubmission> Submissions { get; set; }
}
