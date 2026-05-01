namespace LMS.Domain.Exceptions;

public class HomeworkSubmissionNotFoundException : NotFoundException
{
    public HomeworkSubmissionNotFoundException(Guid submissionId)
        : base($"Homework submission '{submissionId}' not found.")
    {
    }
}
