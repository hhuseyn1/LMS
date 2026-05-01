namespace LMS.Domain.Exceptions;

public class LessonNotFoundException : NotFoundException
{
    public LessonNotFoundException(Guid lessonId)
        : base($"Lesson '{lessonId}' not found.") { }
}
