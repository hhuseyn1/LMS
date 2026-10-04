using LMS.Application.Interfaces;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class AccessService(ApplicationDbContext context) : IAccessService
{
    private readonly ApplicationDbContext _context = context;

    public async Task EnsureGroupAccessAsync(Guid groupId, Guid userId, Roles role)
    {
        switch (role)
        {
            case Roles.Admin:
            case Roles.Manager:
                return;
            case Roles.Teacher:
                if (!await TeachesGroupAsync(userId, groupId))
                    throw new ForbiddenException();
                return;
            case Roles.Student:
                var studentGroupId = await _context.Students
                    .AsNoTracking()
                    .Where(student => student.Id == userId)
                    .Select(student => student.GroupId)
                    .FirstOrDefaultAsync();

                if (studentGroupId != groupId)
                    throw new ForbiddenException();
                return;
            default:
                throw new ForbiddenException();
        }
    }

    public async Task EnsureLessonAccessAsync(Guid lessonId, Guid userId, Roles role)
    {
        if (role is Roles.Admin or Roles.Manager)
            return;

        var lesson = await _context.Lessons
            .AsNoTracking()
            .Where(lesson => lesson.Id == lessonId)
            .Select(lesson => new { lesson.GroupId, lesson.MainTeacherId, lesson.SubstituteTeacherId })
            .FirstOrDefaultAsync()
            ?? throw new LessonNotFoundException(lessonId);

        if (role == Roles.Teacher && (lesson.MainTeacherId == userId || lesson.SubstituteTeacherId == userId))
            return;

        await EnsureGroupAccessAsync(lesson.GroupId, userId, role);
    }

    public async Task EnsureStudentAccessAsync(Guid studentId, Guid userId, Roles role)
    {
        switch (role)
        {
            case Roles.Admin:
            case Roles.Manager:
                return;
            case Roles.Student:
                if (studentId != userId)
                    throw new ForbiddenException();
                return;
            case Roles.Teacher:
                var groupId = await _context.Students
                    .AsNoTracking()
                    .Where(student => student.Id == studentId)
                    .Select(student => student.GroupId)
                    .FirstOrDefaultAsync();

                if (groupId is null || !await TeachesGroupAsync(userId, groupId.Value))
                    throw new ForbiddenException();
                return;
            default:
                throw new ForbiddenException();
        }
    }

    public Task EnsureTeacherAccessAsync(Guid teacherId, Guid userId, Roles role)
    {
        if (role is Roles.Admin or Roles.Manager)
            return Task.CompletedTask;

        if (role == Roles.Teacher && teacherId == userId)
            return Task.CompletedTask;

        throw new ForbiddenException();
    }

    private Task<bool> TeachesGroupAsync(Guid teacherId, Guid groupId) =>
        _context.Groups
            .AsNoTracking()
            .AnyAsync(group => group.Id == groupId && group.Teachers.Any(teacher => teacher.Id == teacherId));
}
