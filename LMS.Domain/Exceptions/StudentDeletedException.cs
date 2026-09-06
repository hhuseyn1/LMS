namespace LMS.Domain.Exceptions;

public class StudentDeletedException : Exception
{
    public StudentDeletedException(string message) : base(message) { }
}
