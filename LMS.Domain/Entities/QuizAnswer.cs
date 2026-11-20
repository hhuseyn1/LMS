namespace LMS.Domain.Entities;

public class QuizAnswer
{
    public Guid Id { get; set; }
    public Guid ParticipantId { get; set; }
    public Guid QuestionId { get; set; }
    public int OptionIndex { get; set; }
    public bool IsCorrect { get; set; }
    public int Points { get; set; }
    public DateTime AnsweredAt { get; set; }

    public QuizParticipant Participant { get; set; } = null!;
    public QuizQuestion Question { get; set; } = null!;
}
