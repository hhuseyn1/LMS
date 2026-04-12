namespace LMS.Domain.Exceptions;

public class ExamNotFoundException : Exception
{
    public ExamNotFoundException(Guid examId) : base($"Exam '{examId}' not found.") { }
}
