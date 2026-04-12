using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface ILessonService
{
    Task<LessonModel[]> GetLessonsForGroupAsync(Guid groupId, DateOnly from, DateOnly to);
    Task<LessonModel[]> GetLessonsForStudentAsync(Guid studentId, DateOnly from, DateOnly to);
    Task<LessonModel[]> GetLessonsForTeacherAsync(Guid teacherId, DateOnly from, DateOnly to);

    Task AssignSubstituteAsync(Guid lessonId, Guid? substituteTeacherId);

    Task OverrideLessonAsync(OverrideLessonRequest request);
}
