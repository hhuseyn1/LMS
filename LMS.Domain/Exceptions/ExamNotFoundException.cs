namespace LMS.Domain.Exceptions;

public class ExamNotFoundException : NotFoundException
{
    public ExamNotFoundException(Guid examId) : base($"Exam '{examId}' not found.") { }
}
