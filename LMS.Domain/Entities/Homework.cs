using LMS.Domain.Models;

namespace LMS.Domain.Entities;

public class Homework : BaseEntity
{
    public Homework()
    {
        Submissions = [];
        Group = null!;
        Lesson = null!;
        CreatedByTeacher = null!;
        Title = null!;
        File = null!;
    }

    public Homework(string title, string? comment, DateTime deadline, string file, Guid groupId, Guid createdByTeacherId, Guid? lessonId, string? banner = null) : this()
    {
        Title = title;
        Comment = comment;
        Deadline = deadline;
        File = file;
        Banner = banner;
        GroupId = groupId;
        LessonId = lessonId;
        CreatedByTeacherId = createdByTeacherId;
        Created = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
    }

    public Guid Id { get; set; }
    public string Title { get; set; }
    public string? Comment { get; set; }
    public Guid GroupId { get; set; }
    public DateTime Deadline { get; set; }
    public DateTime Modified { get; set; }
    public string File { get; set; }
    public string? Banner { get; set; }
    public Guid? LessonId { get; set; }
    public Guid CreatedByTeacherId { get; set; }
    public Group? Group { get; set; }
    public Lesson? Lesson { get; set; }
    public Teacher? CreatedByTeacher { get; set; }
    public ICollection<HomeworkSubmission> Submissions { get; set; }
}
