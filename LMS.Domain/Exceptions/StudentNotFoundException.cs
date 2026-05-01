namespace LMS.Domain.Exceptions;
public class StudentNotFoundException : NotFoundException
{
    public StudentNotFoundException(Guid studentId)
        : base($"Student '{studentId}' not found.")
    {
    }
}
