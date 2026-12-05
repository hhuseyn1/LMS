namespace LMS.Domain.Entities;

/// <summary>A student taking part in a live quiz session.</summary>
public class QuizParticipant
{
    public QuizParticipant()
    {
        Answers = [];
    }

    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public Guid StudentId { get; set; }
    public int Score { get; set; }
    /// <summary>How many times the student left the quiz screen (tab switch, Alt+Tab, leaving fullscreen).</summary>
    public int Violations { get; set; }
    public DateTime? LastViolationAt { get; set; }
    public bool IsBlocked { get; set; }
    public DateTime JoinedAt { get; set; }

    public QuizSession Session { get; set; } = null!;
    public Student Student { get; set; } = null!;
    public ICollection<QuizAnswer> Answers { get; set; }
}
