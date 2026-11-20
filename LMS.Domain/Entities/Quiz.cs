namespace LMS.Domain.Entities;

/// <summary>A set of multiple-choice questions on one topic that a teacher runs live with a group.</summary>
public class Quiz : BaseEntity
{
    public Quiz()
    {
        Title = null!;
        Topic = null!;
        Questions = [];
        Sessions = [];
    }

    public Quiz(string title, string topic, Guid groupId, Guid teacherId) : this()
    {
        Title = title;
        Topic = topic;
        GroupId = groupId;
        TeacherId = teacherId;
        Created = DateTime.UtcNow;
    }

    public Guid Id { get; set; }
    public string Title { get; set; }
    public string Topic { get; set; }
    public Guid GroupId { get; set; }
    public Guid TeacherId { get; set; }

    public Group Group { get; set; } = null!;
    public Teacher Teacher { get; set; } = null!;
    public ICollection<QuizQuestion> Questions { get; set; }
    public ICollection<QuizSession> Sessions { get; set; }
}
