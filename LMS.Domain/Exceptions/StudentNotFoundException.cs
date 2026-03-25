namespace LMS.Domain.Exceptions;
public class StudentNotFoundException : Exception
{
    public StudentNotFoundException(Guid studentId)
        : base($"Student '{studentId}' not found.")
    {
    }
}