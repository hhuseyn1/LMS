namespace LMS.Domain.Exceptions;

public class ExamSubmissionNotFoundException : NotFoundException
{
    public ExamSubmissionNotFoundException(Guid submissionId)
        : base($"Exam submission '{submissionId}' not found.") { }
}
