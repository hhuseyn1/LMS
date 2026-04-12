namespace LMS.Domain.Exceptions;

public class ExamSubmissionNotFoundException : Exception
{
    public ExamSubmissionNotFoundException(Guid submissionId) : base($"Exam submission '{submissionId}' not found.") { }
}
