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
            GroupName = lesson.Group?.Name,
            Date = lesson.Date,
            StartTime = lesson.StartTime,
            Duration = lesson.Duration,
            RoomId = lesson.RoomId,
            RoomName = lesson.Room?.Name,
            MainTeacherId = lesson.MainTeacherId,
            MainTeacherFullName = $"{lesson.MainTeacher.Name} {lesson.MainTeacher.Surname}",
            SubstituteTeacherId = lesson.SubstituteTeacherId,
            SubstituteTeacherFullName = lesson.SubstituteTeacherId.HasValue && lesson.SubstituteTeacher != null
                ? $"{lesson.SubstituteTeacher.Name} {lesson.SubstituteTeacher.Surname}"
                : null,
            IsCancelled = lesson.IsCancelled,
            Note = lesson.Note,
            Topic = lesson.Topic
        };
    }

    public static TeacherLessonCardModel MapToTeacherLessonCardModel(this Lesson lesson)
    {
        return new TeacherLessonCardModel
        {
            LessonId = lesson.Id,
            GroupId = lesson.GroupId,
            GroupName = lesson.Group.Name,
            StartTime = lesson.StartTime,
            EndTime = lesson.StartTime + lesson.Duration,
            RoomName = lesson.Room.Name,
            MainTeacherFullName = $"{lesson.MainTeacher.Name} {lesson.MainTeacher.Surname}",
            SubstituteTeacherId = lesson.SubstituteTeacherId,
            SubstituteTeacherFullName = lesson.SubstituteTeacherId.HasValue && lesson.SubstituteTeacher != null
                ? $"{lesson.SubstituteTeacher.Name} {lesson.SubstituteTeacher.Surname}"
                : null,
            Topic = lesson.Topic
        };
    }

    public static LessonAttendanceDetailsModel MapToAttendanceDetailsModel(this Lesson lesson)
    {
        return new LessonAttendanceDetailsModel
        {
            LessonId = lesson.Id,
            GroupId = lesson.GroupId,
            GroupName = lesson.Group.Name,
            Date = lesson.Date,
            StartTime = lesson.StartTime,
            Duration = lesson.Duration,
            RoomName = lesson.Room.Name,
            MainTeacherFullName = $"{lesson.MainTeacher.Name} {lesson.MainTeacher.Surname}",
            SubstituteTeacherId = lesson.SubstituteTeacherId,
            SubstituteTeacherFullName = lesson.SubstituteTeacherId.HasValue && lesson.SubstituteTeacher != null
                ? $"{lesson.SubstituteTeacher.Name} {lesson.SubstituteTeacher.Surname}"
                : null,
            Topic = lesson.Topic
        };
    }
}
