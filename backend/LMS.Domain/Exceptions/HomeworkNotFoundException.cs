namespace LMS.Domain.Exceptions;
public class HomeworkNotFoundException : NotFoundException
{
    public HomeworkNotFoundException(Guid homeworkId)
        : base($"Homework '{homeworkId}' not found.")
    {
    }
}
