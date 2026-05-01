namespace LMS.Domain.Exceptions;
public class TeacherNotFoundException : NotFoundException
{
    public TeacherNotFoundException(Guid teacherId)
        : base($"Teacher '{teacherId}' not found.")
    {
    }
}
