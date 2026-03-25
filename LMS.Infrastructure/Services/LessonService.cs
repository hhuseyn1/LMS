using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class LessonService(ApplicationDbContext context) : ILessonService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<LessonModel[]> GetLessonsForGroupAsync(Guid groupId, DateOnly from, DateOnly to)
    {
        var exists = await _context.Groups.AnyAsync(g => g.Id == groupId);
        if (!exists)
            throw new GroupNotFoundException(groupId);

        var lessons = await _context.Lessons
            .AsNoTracking()
            .Include(l => l.Group)
            .Include(l => l.MainTeacher)
            .Include(l => l.SubstituteTeacher)
            .Where(l => l.GroupId == groupId && l.Date >= from && l.Date <= to)
            .OrderBy(l => l.Date)
            .ThenBy(l => l.StartTime)
            .ToListAsync();

        return lessons.Select(l => l.MapToModel()).ToArray();
    }

    public async Task<LessonModel[]> GetLessonsForStudentAsync(Guid studentId, DateOnly from, DateOnly to)
    {
        var student = await _context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId);

        if (student is null)
            throw new StudentNotFoundException(studentId);

        var lessons = await _context.Lessons
            .AsNoTracking()
            .Include(l => l.Group)
            .Include(l => l.MainTeacher)
            .Include(l => l.SubstituteTeacher)
            .Where(l => l.GroupId == student.GroupId && l.Date >= from && l.Date <= to)
            .OrderBy(l => l.Date)
            .ThenBy(l => l.StartTime)
            .ToListAsync();

        return lessons.Select(l => l.MapToModel()).ToArray();
    }

    public async Task<LessonModel[]> GetLessonsForTeacherAsync(Guid teacherId, DateOnly from, DateOnly to)
    {
        var teacherExists = await _context.Teachers
            .AsNoTracking()
            .AnyAsync(t => t.Id == teacherId);

        if (!teacherExists)
            throw new TeacherNotFoundException(teacherId);

        var lessons = await _context.Lessons
            .AsNoTracking()
            .Include(l => l.Group)
            .Include(l => l.MainTeacher)
            .Include(l => l.SubstituteTeacher)
            .Where(l =>
                l.Date >= from &&
                l.Date <= to &&
                (l.MainTeacherId == teacherId ||
                 l.SubstituteTeacherId == teacherId))
            .OrderBy(l => l.Date)
            .ThenBy(l => l.StartTime)
            .ToListAsync();

        return lessons.Select(l => l.MapToModel()).ToArray();
    }

    public async Task OverrideLessonAsync(OverrideLessonRequest request)
    {
        if (request.GroupId == Guid.Empty)
            throw new ParameterValidationException(nameof(request.GroupId));

        if (request.MainTeacherId == Guid.Empty)
            throw new ParameterValidationException(nameof(request.MainTeacherId));

        if (request.RoomId <= 0)
            throw new ParameterValidationException(nameof(request.RoomId));

        if (request.Duration <= TimeSpan.Zero)
            throw new ParameterValidationException(nameof(request.Duration));

        var groupExists = await _context.Groups.AnyAsync(g => g.Id == request.GroupId);
        if (!groupExists)
            throw new GroupNotFoundException(request.GroupId);

        var teacherExists = await _context.Teachers.AnyAsync(t => t.Id == request.MainTeacherId);
        if (!teacherExists)
            throw new TeacherNotFoundException(request.MainTeacherId);

        var roomExists = await _context.Rooms.AnyAsync(r => r.Id == request.RoomId);
        if (!roomExists)
            throw new RoomNotFoundException(request.RoomId);

        if (request.SubstituteTeacherId.HasValue)
        {
            var subExists = await _context.Teachers.AnyAsync(t => t.Id == request.SubstituteTeacherId.Value);
            if (!subExists)
                throw new TeacherNotFoundException(request.SubstituteTeacherId.Value);
        }
        await EnsureTeacherInGroupAsync(request.GroupId, request.MainTeacherId);

        await ValidateLessonConflictsAsync(
            lessonId: request.LessonId,
            groupId: request.GroupId,
            teacherId: request.MainTeacherId,
            roomId: request.RoomId,
            date: request.Date,
            startTime: request.StartTime,
            duration: request.Duration,
            substituteTeacherId: request.SubstituteTeacherId);

        Lesson? lesson = null;

        if (request.LessonId.HasValue)
        {
            lesson = await _context.Lessons
                .FirstOrDefaultAsync(l => l.Id == request.LessonId.Value);

            if (lesson is null)
                throw new LessonNotFoundException(request.LessonId.Value);
        }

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
    }

    private async Task EnsureTeacherInGroupAsync(Guid groupId, Guid teacherId)
    {
        bool alreadyInGroup = await _context.Groups
            .Where(g => g.Id == groupId)
            .SelectMany(g => g.Teachers)
            .AnyAsync(t => t.Id == teacherId);

        if (alreadyInGroup)
            return;

        var group = await _context.Groups.FirstOrDefaultAsync(g => g.Id == groupId)
                    ?? throw new GroupNotFoundException(groupId);

        var teacher = await _context.Teachers
            .Include(t => t.MyGroups)
            .FirstOrDefaultAsync(t => t.Id == teacherId)
            ?? throw new TeacherNotFoundException(teacherId);

        teacher.MyGroups.Add(group);
    }


    private async Task ValidateLessonConflictsAsync(Guid? lessonId, Guid groupId, Guid teacherId, int roomId, DateOnly date, TimeSpan startTime, TimeSpan duration, Guid? substituteTeacherId = null)
    {
        var endTime = startTime + duration;

        bool teacherConflict = await _context.Lessons
             .Where(l => l.Id != lessonId && l.Date == date && !l.IsCancelled)
             .Where(l =>
                 l.MainTeacherId == teacherId ||
                 l.SubstituteTeacherId == teacherId ||
                 (substituteTeacherId.HasValue &&
                  (l.MainTeacherId == substituteTeacherId.Value ||
                   l.SubstituteTeacherId == substituteTeacherId.Value)))
             .Where(l => l.StartTime < endTime && startTime < l.StartTime + l.Duration)
             .AnyAsync();


        if (teacherConflict)
            throw new TeacherScheduleConflictException(teacherId);

        bool roomConflict = await _context.Lessons
            .Where(l => l.Id != lessonId && l.Date == date && !l.IsCancelled && l.RoomId == roomId)
            .Where(l => l.StartTime < endTime && startTime < l.StartTime + l.Duration)
            .AnyAsync();

        if (roomConflict)
            throw new RoomScheduleConflictException(roomId);

        bool groupConflict = await _context.Lessons
            .Where(l => l.Id != lessonId && l.Date == date && !l.IsCancelled && l.GroupId == groupId)
            .Where(l => l.StartTime < endTime && startTime < l.StartTime + l.Duration)
            .AnyAsync();

        if (groupConflict)
            throw new GroupScheduleConflictException(groupId);
    }
}