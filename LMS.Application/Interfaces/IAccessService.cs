using LMS.Domain.Enums;

namespace LMS.Application.Interfaces;

public interface IAccessService
{
    Task EnsureGroupAccessAsync(Guid groupId, Guid userId, Roles role);
    Task EnsureLessonAccessAsync(Guid lessonId, Guid userId, Roles role);
    Task EnsureStudentAccessAsync(Guid studentId, Guid userId, Roles role);
    Task EnsureTeacherAccessAsync(Guid teacherId, Guid userId, Roles role);
}
