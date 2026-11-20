namespace LMS.Domain.Exceptions;

public class QuizNotFoundException : NotFoundException
{
    public QuizNotFoundException(Guid quizId) : base($"Quiz '{quizId}' not found.") { }
}
