namespace LMS.Domain.Exceptions;

public class QuizSessionNotFoundException : NotFoundException
{
    public QuizSessionNotFoundException(Guid sessionId) : base($"Quiz session '{sessionId}' not found.") { }
}
