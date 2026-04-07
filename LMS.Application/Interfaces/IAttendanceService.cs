using LMS.Domain.Enums;
using LMS.Domain.Models;

namespace LMS.Application.Interfaces;

public interface IAttendanceService
{
    Task<TeacherLessonCardModel[]> GetLessonsByDateAsync(Guid teacherId, DateOnly date);
    Task<LessonAttendanceDetailsModel> GetLessonDetailsAsync(Guid lessonId);

    Task UpdateLessonTopicAsync(Guid lessonId, string topic);
    Task UpdateSubstituteTeacherAsync(Guid lessonId, Guid? substituteTeacherId);
    Task UpdateStudentAttendanceAsync(Guid lessonId, Guid studentId, AttendanceStatus status, int? mark);

    Task<StudentAttendanceHistoryItemModel[]> GetStudentAttendanceHistoryAsync(Guid studentId);
}

