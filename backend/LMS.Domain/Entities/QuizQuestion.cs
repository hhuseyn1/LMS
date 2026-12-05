namespace LMS.Domain.Entities;

public class QuizQuestion
{
    public QuizQuestion()
    {
        Text = null!;
        Options = [];
    }

    public Guid Id { get; set; }
    public Guid QuizId { get; set; }
    public int Order { get; set; }
    public string Text { get; set; }
    public List<string> Options { get; set; }
    public int CorrectOptionIndex { get; set; }
    public int TimeLimitSeconds { get; set; }

    public Quiz Quiz { get; set; } = null!;
}
