using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

/// <summary>One live run of a quiz. The teacher opens it on the day and moves through the questions.</summary>
public class QuizSession
{
    public QuizSession()
    {
        Participants = [];
    }

    public Guid Id { get; set; }
    public Guid QuizId { get; set; }
    public Guid TeacherId { get; set; }
    public QuizSessionStatus Status { get; set; }
    /// <summary>Index into the quiz's ordered questions; -1 while in the lobby.</summary>
    public int CurrentQuestionIndex { get; set; } = -1;
    public DateTime? QuestionStartedAt { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }

    public Quiz Quiz { get; set; } = null!;
    public Teacher Teacher { get; set; } = null!;
    public ICollection<QuizParticipant> Participants { get; set; }
}
