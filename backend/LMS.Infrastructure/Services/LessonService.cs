using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class LessonService(ApplicationDbContext context, IGroupService groupService, IAccessService accessService) : ILessonService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IAccessService _accessService = accessService;
    private readonly IGroupService _groupService = groupService;

    public async Task<LessonModel[]> GetLessonsForGroupAsync(Guid groupId, DateOnly from, DateOnly to)
    {
        var exists = await _context.Groups.AnyAsync(group => group.Id == groupId);

        if (!exists)
            throw new GroupNotFoundException(groupId);

        return await _context.Lessons
            .AsNoTracking()
            .Include(lesson => lesson.Group)
            .Include(lesson => lesson.Room)
            .Include(lesson => lesson.MainTeacher)
            .Include(lesson => lesson.SubstituteTeacher)
            .Where(lesson => lesson.GroupId == groupId && lesson.Date >= from && lesson.Date <= to)
            .OrderBy(lesson => lesson.Date)
            .ThenBy(lesson => lesson.StartTime)
            .Select(lesson => lesson.MapToModel())
            .ToArrayAsync();
    }

    public async Task<LessonModel[]> GetLessonsForStudentAsync(Guid studentId, DateOnly from, DateOnly to, Guid callerId, Roles callerRole)
    {
        await _accessService.EnsureStudentAccessAsync(studentId, callerId, callerRole);

        var student = await _context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(student => student.Id == studentId);

        if (student is null)
            throw new StudentNotFoundException(studentId);

        if (student.GroupId is null)
            return [];

        return await _context.Lessons
            .AsNoTracking()
            .Include(lesson => lesson.Group)
            .Include(lesson => lesson.Room)
            .Include(lesson => lesson.MainTeacher)
            .Include(lesson => lesson.SubstituteTeacher)
            .Where(lesson => lesson.GroupId == student.GroupId && lesson.Date >= from && lesson.Date <= to)
            .OrderBy(lesson => lesson.Date)
            .ThenBy(lesson => lesson.StartTime)
            .Select(lesson => lesson.MapToModel())
            .ToArrayAsync();
    }

    public async Task<LessonModel[]> GetLessonsForTeacherAsync(Guid teacherId, DateOnly from, DateOnly to, Guid callerId, Roles callerRole)
    {
        await _accessService.EnsureTeacherAccessAsync(teacherId, callerId, callerRole);

        var teacherExists = await _context.Teachers
            .AsNoTracking()
            .AnyAsync(teacher => teacher.Id == teacherId);

        if (!teacherExists)
            throw new TeacherNotFoundException(teacherId);

        return await _context.Lessons
            .AsNoTracking()
            .Include(lesson => lesson.Group)
            .Include(lesson => lesson.Room)
            .Include(lesson => lesson.MainTeacher)
            .Include(lesson => lesson.SubstituteTeacher)
            .Where(lesson =>
                lesson.Date >= from &&
                lesson.Date <= to &&
                (lesson.MainTeacherId == teacherId || lesson.SubstituteTeacherId == teacherId))
            .OrderBy(lesson => lesson.Date)
            .ThenBy(lesson => lesson.StartTime)
            .Select(lesson => lesson.MapToModel())
            .ToArrayAsync();
    }

    public async Task AssignSubstituteAsync(Guid lessonId, Guid? substituteTeacherId)
    {
        var lesson = await _context.Lessons
            .FirstOrDefaultAsync(lesson => lesson.Id == lessonId)
            ?? throw new LessonNotFoundException(lessonId);

        if (substituteTeacherId.HasValue && substituteTeacherId.Value == lesson.MainTeacherId)
        {
            throw new ParameterValidationException(
                nameof(substituteTeacherId),
                "The substitute teacher cannot be the same person as the main teacher.");
        }

        if (substituteTeacherId.HasValue)
        {
            var substituteExists = await _context.Teachers.AnyAsync(teacher => teacher.Id == substituteTeacherId.Value);
            if (!substituteExists)
                throw new TeacherNotFoundException(substituteTeacherId.Value);

            await using var transaction = await _context.Database.BeginTransactionAsync();
            await _context.Database.AcquireScheduleLocksAsync(teacherIds: [substituteTeacherId.Value]);

            var endTime = lesson.StartTime + lesson.Duration;
            var conflict = await _context.Lessons
                .Where(other => other.Id != lesson.Id
                             && !other.IsCancelled
                             && other.Date == lesson.Date
                             && (other.MainTeacherId == substituteTeacherId.Value
                                 || other.SubstituteTeacherId == substituteTeacherId.Value)
                             && other.StartTime < endTime
                             && lesson.StartTime < other.StartTime + other.Duration)
                .AnyAsync();

            if (conflict)
                throw new TeacherScheduleConflictException(substituteTeacherId.Value);

            lesson.SubstituteTeacherId = substituteTeacherId;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return;
        }

        lesson.SubstituteTeacherId = substituteTeacherId;
        await _context.SaveChangesAsync();
    }

    public async Task OverrideLessonAsync(OverrideLessonRequest request)
    {
        var groupExists = await _context.Groups.AnyAsync(group => group.Id == request.GroupId);
        if (!groupExists)
            throw new GroupNotFoundException(request.GroupId);

        Lesson? lesson = null;

        if (request.LessonId.HasValue)
        {
            lesson = await _context.Lessons
                .FirstOrDefaultAsync(lesson => lesson.Id == request.LessonId.Value)
                ?? throw new LessonNotFoundException(request.LessonId.Value);

            // Conflicts and teacher membership below are checked against the group in the request.
            if (lesson.GroupId != request.GroupId)
                throw new ParameterValidationException(nameof(request.GroupId), "This lesson belongs to another group.");
        }

        var teacherExists = await _context.Teachers.AnyAsync(teacher => teacher.Id == request.MainTeacherId);
        if (!teacherExists)
            throw new TeacherNotFoundException(request.MainTeacherId);

        var roomExists = await _context.Rooms.AnyAsync(room => room.Id == request.RoomId);
        if (!roomExists)
            throw new RoomNotFoundException(request.RoomId);

        if (request.SubstituteTeacherId.HasValue)
        {
            if (request.SubstituteTeacherId.Value == request.MainTeacherId)
            {
                throw new ParameterValidationException(
                    nameof(request.SubstituteTeacherId),
                    "The substitute teacher cannot be the same person as the main teacher.");
            }

            var subExists = await _context.Teachers.AnyAsync(teacher => teacher.Id == request.SubstituteTeacherId.Value);
            if (!subExists)
                throw new TeacherNotFoundException(request.SubstituteTeacherId.Value);
        }

        await _groupService.EnsureTeacherInGroupAsync(request.MainTeacherId, request.GroupId);

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var lockTeacherIds = request.SubstituteTeacherId.HasValue
            ? new[] { request.MainTeacherId, request.SubstituteTeacherId.Value }
            : [request.MainTeacherId];

        await _context.Database.AcquireScheduleLocksAsync(
            teacherIds: lockTeacherIds,
            roomId: request.RoomId,
            groupId: request.GroupId);

        await ValidateLessonConflictsAsync(
            lessonId: request.LessonId,
            groupId: request.GroupId,
            teacherId: request.MainTeacherId,
            roomId: request.RoomId,
            date: request.Date,
            startTime: request.StartTime,
            duration: request.Duration,
            substituteTeacherId: request.SubstituteTeacherId);

        if (lesson is null)
        {
            lesson = new Lesson
            {
                Id = Guid.NewGuid(),
                GroupId = request.GroupId,
                Date = request.Date,
                StartTime = request.StartTime,
                Duration = request.Duration,
                RoomId = request.RoomId,
                MainTeacherId = request.MainTeacherId,
                SubstituteTeacherId = request.SubstituteTeacherId,
                IsCancelled = request.IsCancelled,
                Note = request.Note
            };

            _context.Lessons.Add(lesson);
        }
        else
        {
            lesson.Date = request.Date;
            lesson.StartTime = request.StartTime;
            lesson.Duration = request.Duration;
            lesson.RoomId = request.RoomId;
            lesson.MainTeacherId = request.MainTeacherId;
            lesson.SubstituteTeacherId = request.SubstituteTeacherId;
            lesson.IsCancelled = request.IsCancelled;
            lesson.Note = request.Note;
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private async Task ValidateLessonConflictsAsync(
        Guid? lessonId,
        Guid groupId,
        Guid teacherId,
        int roomId,
        DateOnly date,
        TimeSpan startTime,
        TimeSpan duration,
        Guid? substituteTeacherId = null)
    {
        var endTime = startTime + duration;

        bool teacherConflict = await _context.Lessons
             .Where(lesson => lesson.Id != lessonId && lesson.Date == date && !lesson.IsCancelled)
             .Where(lesson =>
                 lesson.MainTeacherId == teacherId ||
                 lesson.SubstituteTeacherId == teacherId ||
                 (substituteTeacherId.HasValue &&
                  (lesson.MainTeacherId == substituteTeacherId.Value ||
                   lesson.SubstituteTeacherId == substituteTeacherId.Value)))
             .Where(lesson => lesson.StartTime < endTime && startTime < lesson.StartTime + lesson.Duration)
             .AnyAsync();

        if (teacherConflict)
            throw new TeacherScheduleConflictException(teacherId);

        bool roomConflict = await _context.Lessons
            .Where(lesson => lesson.Id != lessonId && lesson.Date == date && !lesson.IsCancelled && lesson.RoomId == roomId)
            .Where(lesson => lesson.StartTime < endTime && startTime < lesson.StartTime + lesson.Duration)
            .AnyAsync();

        if (roomConflict)
            throw new RoomScheduleConflictException();

        bool groupConflict = await _context.Lessons
            .Where(lesson => lesson.Id != lessonId && lesson.Date == date && !lesson.IsCancelled && lesson.GroupId == groupId)
            .Where(lesson => lesson.StartTime < endTime && startTime < lesson.StartTime + lesson.Duration)
            .AnyAsync();

        if (groupConflict)
            throw new GroupScheduleConflictException(groupId);
    }
}
