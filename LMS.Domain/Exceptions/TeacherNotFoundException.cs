namespace LMS.Domain.Exceptions;
public class TeacherNotFoundException : Exception
{
    public TeacherNotFoundException(Guid teacherId)
        : base($"Teacher '{teacherId}' not found.")
    {
    }
}