namespace LMS.Domain.Exceptions;

public class CourseNotFoundException : NotFoundException
{
    public CourseNotFoundException()
        : base("Course not found.")
    { }

    public CourseNotFoundException(Guid courseId)
        : base($"Course '{courseId}' not found.")
    { }
}
