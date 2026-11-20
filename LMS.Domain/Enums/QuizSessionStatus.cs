namespace LMS.Domain.Enums;

/// <summary>Where a live quiz session is in its flow. The teacher moves it forward.</summary>
public enum QuizSessionStatus
{
    /// <summary>Students are joining; no question is shown yet.</summary>
    Lobby = 0,
    /// <summary>A question is open for answers.</summary>
    Question = 1,
    /// <summary>The current question is closed and its correct answer is shown.</summary>
    Reveal = 2,
    Finished = 3,
}
