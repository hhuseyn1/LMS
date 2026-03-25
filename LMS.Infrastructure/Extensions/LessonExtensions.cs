using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class LessonExtensions
{
    public static LessonModel MapToModel(this Lesson lesson)
    {
        return new LessonModel
        {
            Id = lesson.Id,
            GroupId = lesson.GroupId,
            Date = lesson.Date,
            StartTime = lesson.StartTime,
            Duration = lesson.Duration,
            RoomId = lesson.RoomId,
            MainTeacherId = lesson.MainTeacherId,
            MainTeacherFullName = $"{lesson.MainTeacher.Name} {lesson.MainTeacher.Surname}",
            SubstituteTeacherId = lesson.SubstituteTeacherId,
            IsCancelled = lesson.IsCancelled,
            Note = lesson.Note
        };
    }
}