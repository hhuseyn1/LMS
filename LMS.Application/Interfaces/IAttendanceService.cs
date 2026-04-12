using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IAttendanceService
{
    Task<TeacherLessonCardModel[]> GetLessonsByDateAsync(Guid teacherId, DateOnly date);
    Task<LessonAttendanceDetailsModel> GetLessonDetailsAsync(Guid lessonId);

    Task UpdateLessonTopicAsync(Guid lessonId, string topic);

    Task UpdateStudentAttendanceAsync(
        Guid lessonId,
        Guid studentId,
        UpdateStudentAttendanceRequest request,
        Guid currentUserId,
        bool enforceConductingTeacherValidation);

    Task<StudentAttendanceHistoryItemModel[]> GetStudentAttendanceHistoryAsync(Guid studentId);
}
