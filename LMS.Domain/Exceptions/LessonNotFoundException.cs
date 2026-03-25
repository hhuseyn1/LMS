namespace LMS.Domain.Exceptions;

public class LessonNotFoundException : Exception
{
    public LessonNotFoundException(Guid lessonId)
        : base($"Lesson '{lessonId}' not found.") { }
}
