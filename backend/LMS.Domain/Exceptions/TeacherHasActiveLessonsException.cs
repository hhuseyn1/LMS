namespace LMS.Domain.Exceptions;

public class TeacherHasActiveLessonsException : Exception
{
    public TeacherHasActiveLessonsException(Guid teacherId)
        : base($"Teacher '{teacherId}' has upcoming lessons or active schedule rules. Provide a replacement teacher.") { }
}
