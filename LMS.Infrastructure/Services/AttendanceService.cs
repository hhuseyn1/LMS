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

public class AttendanceService(ApplicationDbContext context) : IAttendanceService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<TeacherLessonCardModel[]> GetLessonsByDateAsync(Guid teacherId, DateOnly date)
    {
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

    public async Task<LessonAttendanceDetailsModel> GetLessonDetailsAsync(Guid lessonId)
    {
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

        var students = await _context.Students
            .AsNoTracking()
            .Where(student => student.GroupId == lesson.GroupId)
            .OrderBy(student => student.Surname)
            .ThenBy(student => student.Name)
            .Select(student => new
            {
                Student = student,
                Attendance = _context.LessonAttendances
                    .FirstOrDefault(attendance => attendance.LessonId == lessonId && attendance.StudentId == student.Id)
            })
            .Select(lessonStudent => new LessonAttendanceStudentModel
            {
                StudentId = lessonStudent.Student.Id,
                StudentFullName = $"{lessonStudent.Student.Name} {lessonStudent.Student.Surname}",
                Status = lessonStudent.Attendance != null ? (AttendanceStatus?)lessonStudent.Attendance.Status : null,
                Mark = lessonStudent.Attendance != null ? lessonStudent.Attendance.Mark : null,
                Note = lessonStudent.Attendance != null ? lessonStudent.Attendance.Note : null
            })
            .ToArrayAsync();

        lesson.Students = students;
        return lesson;
    }

    public async Task UpdateLessonTopicAsync(Guid lessonId, string topic)
    {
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
        if (request.Mark.HasValue && (request.Mark.Value < 1 || request.Mark.Value > 12))
            throw new ParameterValidationException("Mark must be between 1 and 12.");

        var lesson = await _context.Lessons
            .AsNoTracking()
            .FirstOrDefaultAsync(lesson => lesson.Id == lessonId)
            ?? throw new LessonNotFoundException(lessonId);

        if (enforceConductingTeacherValidation)
        {
            if (request.IsConductedBySubstitute)
            {
                if (lesson.SubstituteTeacherId is null)
                {
                    throw new ParameterValidationException(
                        nameof(request.IsConductedBySubstitute),
                        "This lesson does not have a substitute teacher assigned.");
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

        var attendance = await _context.LessonAttendances
            .FirstOrDefaultAsync(attendance => attendance.LessonId == lessonId && attendance.StudentId == studentId);

        if (attendance is null)
        {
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
            attendance.Status = request.Status;
            attendance.Mark = request.Mark;
        }

        await _context.SaveChangesAsync();
    }

    public async Task<StudentAttendanceHistoryItemModel[]> GetStudentAttendanceHistoryAsync(Guid studentId)
    {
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
