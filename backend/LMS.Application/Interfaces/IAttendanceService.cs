using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IAttendanceService
{
    Task<TeacherLessonCardModel[]> GetLessonsByDateAsync(Guid teacherId, DateOnly date, Guid callerId, Roles callerRole);
    Task<LessonAttendanceDetailsModel> GetLessonDetailsAsync(Guid lessonId, Guid callerId, Roles callerRole);

    Task UpdateLessonTopicAsync(Guid lessonId, string topic, Guid callerId, Roles callerRole);

    Task UpdateStudentAttendanceAsync(
        Guid lessonId,
        Guid studentId,
        UpdateStudentAttendanceRequest request,
        Guid currentUserId,
        bool enforceConductingTeacherValidation);

    Task<StudentAttendanceHistoryItemModel[]> GetStudentAttendanceHistoryAsync(Guid studentId, Guid callerId, Roles callerRole);
}
