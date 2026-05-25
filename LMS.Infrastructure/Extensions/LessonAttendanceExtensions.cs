using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class LessonAttendanceExtensions
{
    public static StudentAttendanceHistoryItemModel MapToHistoryItemModel(this LessonAttendance attendance)
    {
        var teacherFullName = attendance.Lesson.SubstituteTeacherId.HasValue && attendance.Lesson.SubstituteTeacher != null
            ? $"{attendance.Lesson.SubstituteTeacher.Name} {attendance.Lesson.SubstituteTeacher.Surname}"
            : $"{attendance.Lesson.MainTeacher.Name} {attendance.Lesson.MainTeacher.Surname}";

        return new StudentAttendanceHistoryItemModel
        {
            LessonId = attendance.LessonId,
            Date = attendance.Lesson.Date,
            Topic = attendance.Lesson.Topic,
            TeacherFullName = teacherFullName,
            Status = attendance.Status,
            Mark = attendance.Mark,
            StartTime = attendance.Lesson.StartTime,
            Duration = attendance.Lesson.Duration
        };
    }
}
