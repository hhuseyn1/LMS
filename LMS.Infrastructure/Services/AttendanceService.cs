using LMS.Application.Constants;
using LMS.Application.Helpers;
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

public class AttendanceService(ApplicationDbContext context, IAccessService accessService) : IAttendanceService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IAccessService _accessService = accessService;

    public async Task<TeacherLessonCardModel[]> GetLessonsByDateAsync(Guid teacherId, DateOnly date, Guid callerId, Roles callerRole)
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
                lesson.Date == date &&
                (lesson.MainTeacherId == teacherId || lesson.SubstituteTeacherId == teacherId) &&
                !lesson.IsCancelled)
            .OrderBy(lesson => lesson.StartTime)
            .Select(lesson => lesson.MapToTeacherLessonCardModel())
            .ToArrayAsync();
    }

    public async Task<LessonAttendanceDetailsModel> GetLessonDetailsAsync(Guid lessonId, Guid callerId, Roles callerRole)
    {
        await _accessService.EnsureLessonAccessAsync(lessonId, callerId, callerRole);

        var lesson = await _context.Lessons
            .AsNoTracking()
            .Include(lesson => lesson.Group)
            .Include(lesson => lesson.Room)
            .Include(lesson => lesson.MainTeacher)
            .Include(lesson => lesson.SubstituteTeacher)
            .Where(lesson => lesson.Id == lessonId)
            .Select(lesson => lesson.MapToAttendanceDetailsModel())
            .FirstOrDefaultAsync();

        if (lesson is null)
            throw new LessonNotFoundException(lessonId);

        var lessonDayEnd = DateTime.SpecifyKind(lesson.Date.ToDateTime(TimeOnly.MaxValue), DateTimeKind.Utc);
        var students = await _context.Students
            .AsNoTracking()
            .Where(student => student.GroupId == lesson.GroupId
                && student.GraduatedAt == null
                && _context.StudentGroupHistories
                    .Where(h => h.StudentId == student.Id && h.LeftAt == null)
                    .All(h => h.JoinedAt <= lessonDayEnd))
            .ToArrayAsync();

        var attendances = await _context.LessonAttendances
            .AsNoTracking()
            .Where(attendance => attendance.LessonId == lessonId)
            .ToDictionaryAsync(attendance => attendance.StudentId);

        lesson.Students = students
            .OrderBy(student => student.Surname)
            .ThenBy(student => student.Name)
            .Select(student =>
            {
                attendances.TryGetValue(student.Id, out var attendance);
                return new LessonAttendanceStudentModel
                {
                    StudentId = student.Id,
                    StudentFullName = $"{student.Name} {student.Surname}",
                    PhotoUrl = student.PhotoUrl,
                    Status = attendance?.Status,
                    Mark = attendance?.Mark,
                    Note = attendance?.Note,
                    IsFrozen = student.IsFrozen
                };
            })
            .ToArray();

        return lesson;
    }

    public async Task UpdateLessonTopicAsync(Guid lessonId, string topic, Guid callerId, Roles callerRole)
    {
        await _accessService.EnsureLessonAccessAsync(lessonId, callerId, callerRole);

        var lesson = await _context.Lessons
            .FirstOrDefaultAsync(lesson => lesson.Id == lessonId)
            ?? throw new LessonNotFoundException(lessonId);

        lesson.Topic = string.IsNullOrWhiteSpace(topic) ? null : topic.Trim();
        await _context.SaveChangesAsync();
    }

    public async Task UpdateStudentAttendanceAsync(
        Guid lessonId,
        Guid studentId,
        UpdateStudentAttendanceRequest request,
        Guid currentUserId,
        bool enforceConductingTeacherValidation)
    {
        if (request.Mark.HasValue && (request.Mark.Value < AppConstants.MinMark || request.Mark.Value > AppConstants.MaxMark))
            throw new ParameterValidationException($"Mark must be between {AppConstants.MinMark} and {AppConstants.MaxMark}.");

        var lesson = await _context.Lessons
            .AsNoTracking()
            .FirstOrDefaultAsync(lesson => lesson.Id == lessonId)
            ?? throw new LessonNotFoundException(lessonId);

        if (lesson.IsCancelled)
            throw new ParameterValidationException("Cannot record attendance for a cancelled lesson.");

        var bakuToday = DateOnly.FromDateTime(BakuTimeConverter.ToBaku(DateTime.UtcNow));
        if (lesson.Date > bakuToday)
            throw new ParameterValidationException("Cannot record attendance for a future lesson.");

        if (enforceConductingTeacherValidation)
        {
            if (request.IsConductedBySubstitute)
            {
                if (lesson.SubstituteTeacherId is null)
                {
                    throw new ParameterValidationException(nameof(request.IsConductedBySubstitute),"This lesson does not have a substitute teacher assigned.");
                }

                if (lesson.SubstituteTeacherId != currentUserId)
                    throw new ForbiddenException();
            }
            else
            {
                if (lesson.MainTeacherId != currentUserId)
                    throw new ForbiddenException();
            }
        }

        var student = await _context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (student.GroupId is null || student.GroupId != lesson.GroupId)
            throw new ForbiddenException();

        var lessonDayEnd = DateTime.SpecifyKind(lesson.Date.ToDateTime(TimeOnly.MaxValue), DateTimeKind.Utc);
        var joinedAt = await _context.StudentGroupHistories
            .Where(h => h.StudentId == studentId && h.LeftAt == null)
            .Select(h => (DateTime?)h.JoinedAt)
            .FirstOrDefaultAsync();
        if (joinedAt.HasValue && joinedAt.Value > lessonDayEnd)
            throw new ForbiddenException();

        if (student.IsFrozen && request.Status != AttendanceStatus.QB)
            throw new ParameterValidationException("Only QB status can be recorded for a student with a frozen account.");

        if (student.IsOnAcademicLeave && request.Status != AttendanceStatus.QB)
            throw new ParameterValidationException("Student is on academic leave. Only QB status is allowed.");

        var attendance = await _context.LessonAttendances
            .FirstOrDefaultAsync(attendance => attendance.LessonId == lessonId && attendance.StudentId == studentId);

        if (attendance is null)
        {
            _context.RecordGradeChange(GradeAuditKind.Lesson, lessonId, studentId, currentUserId, null, request.Mark);

            attendance = new LessonAttendance
            {
                LessonId = lessonId,
                StudentId = studentId,
                Status = request.Status,
                Mark = request.Mark,
                Note = null
            };

            _context.LessonAttendances.Add(attendance);
        }
        else
        {
            _context.RecordGradeChange(GradeAuditKind.Lesson, lessonId, studentId, currentUserId, attendance.Mark, request.Mark);

            attendance.Status = request.Status;
            attendance.Mark = request.Mark;
        }

        await _context.SaveChangesAsync();
    }

    public async Task<StudentAttendanceHistoryItemModel[]> GetStudentAttendanceHistoryAsync(Guid studentId, Guid callerId, Roles callerRole)
    {
        await _accessService.EnsureStudentAccessAsync(studentId, callerId, callerRole);

        var studentExists = await _context.Students
            .AsNoTracking()
            .AnyAsync(student => student.Id == studentId);

        if (!studentExists)
            throw new StudentNotFoundException(studentId);

        return await _context.LessonAttendances
            .AsNoTracking()
            .Include(attendance => attendance.Lesson)
                .ThenInclude(lesson => lesson.MainTeacher)
            .Include(attendance => attendance.Lesson)
                .ThenInclude(lesson => lesson.SubstituteTeacher)
            .Where(attendance => attendance.StudentId == studentId)
            .OrderByDescending(attendance => attendance.Lesson.Date)
            .ThenByDescending(attendance => attendance.Lesson.StartTime)
            .Select(attendance => attendance.MapToHistoryItemModel())
            .ToArrayAsync();
    }
}
