namespace LMS.Domain.Exceptions;

public class HomeworkSubmissionNotFoundException : Exception
{
    public HomeworkSubmissionNotFoundException(Guid submissionId)
        : base($"Homework submission '{submissionId}' not found.")
    {
    }
}