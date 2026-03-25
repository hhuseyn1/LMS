namespace LMS.Domain.Exceptions;
public class HomeworkNotFoundException : Exception
{
    public HomeworkNotFoundException(Guid homeworkId)
        : base($"Homework '{homeworkId}' not found.")
    {
    }
}