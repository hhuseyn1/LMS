using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class TeacherReviewService(ApplicationDbContext context, IEmailService emailService) : ITeacherReviewService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IEmailService _emailService = emailService;

    public async Task<PendingReviewModel[]> GetPendingAsync(Guid studentId)
    {
        var student = await _context.Students
            .AsNoTracking()
            .Include(s => s.Group)
            .FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (student.GroupId == null)
            return [];

        // Lesson times are stored in Baku local time; compare against Baku "now".
        var bakuNow = BakuTimeConverter.ToBaku(DateTime.UtcNow);
        var today = DateOnly.FromDateTime(bakuNow);
        var nowTime = bakuNow.TimeOfDay;

        var todayLessons = await _context.Lessons
            .AsNoTracking()
            .Include(l => l.MainTeacher)
            .Include(l => l.SubstituteTeacher)
            .Where(l => l.GroupId == student.GroupId.Value && l.Date == today)
            .ToArrayAsync();

        var alreadyReviewedLessonIds = await _context.TeacherReviews
            .AsNoTracking()
            .Where(r => r.StudentId == studentId && todayLessons.Select(l => l.Id).Contains(r.LessonId))
            .Select(r => r.LessonId)
            .ToArrayAsync();

        var pending = todayLessons
            .Where(l => (l.StartTime + l.Duration) < nowTime && !alreadyReviewedLessonIds.Contains(l.Id))
            .Select(l =>
            {
                var teacher = l.SubstituteTeacherId.HasValue && l.SubstituteTeacher != null
                    ? l.SubstituteTeacher
                    : l.MainTeacher;
                return new PendingReviewModel
                {
                    LessonId = l.Id,
                    TeacherId = teacher.Id,
                    TeacherName = $"{teacher.Name} {teacher.Surname}",
                    Date = l.Date,
                    StartTime = l.StartTime,
                    Duration = l.Duration
                };
            })
            .ToArray();

        return pending;
    }

    public async Task SubmitAsync(SubmitTeacherReviewRequest request, Guid studentId)
    {
        if (request.Stars < 1 || request.Stars > 5)
            throw new ParameterValidationException("Stars", "Rating must be between 1 and 5.");

        var lesson = await _context.Lessons.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == request.LessonId)
            ?? throw new ParameterValidationException("LessonId", "Lesson not found.");

        var alreadyExists = await _context.TeacherReviews.AnyAsync(
            r => r.StudentId == studentId && r.LessonId == request.LessonId);

        if (alreadyExists)
            throw new ParameterValidationException("LessonId", "You have already reviewed this lesson.");

        var review = new TeacherReview
        {
            Id = Guid.NewGuid(),
            TeacherId = request.TeacherId,
            StudentId = studentId,
            LessonId = request.LessonId,
            Stars = request.Stars,
            Comment = request.Comment?.Trim(),
            Created = DateTime.UtcNow
        };

        _context.TeacherReviews.Add(review);
        await _context.SaveChangesAsync();

        if (request.Stars <= 3)
        {
            var teacher = await _context.Teachers.AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == request.TeacherId);

            if (teacher != null)
            {
                try
                {
                    await _emailService.SendLowRatingNotificationAsync(
                        teacher.Email,
                        $"{teacher.Name} {teacher.Surname}",
                        request.Stars);
                }
                catch { /* email failure should not break the submit */ }
            }
        }
    }

    public async Task<TeacherReviewModel[]> GetAllAsync()
    {
        return await _context.TeacherReviews
            .AsNoTracking()
            .Include(r => r.Teacher)
            .OrderByDescending(r => r.Created)
            .Select(r => new TeacherReviewModel
            {
                Id = r.Id,
                TeacherName = r.Teacher.Name + " " + r.Teacher.Surname,
                Stars = r.Stars,
                Comment = r.Comment,
                CreatedAt = BakuTimeConverter.ToBaku(r.Created)
            })
            .ToArrayAsync();
    }

    public async Task<TeacherRatingModel[]> GetRatingsAsync()
    {
        var grouped = await _context.TeacherReviews
            .AsNoTracking()
            .Include(r => r.Teacher)
            .GroupBy(r => new { r.TeacherId, r.Teacher.Name, r.Teacher.Surname })
            .Select(g => new TeacherRatingModel
            {
                TeacherId = g.Key.TeacherId,
                TeacherName = g.Key.Name + " " + g.Key.Surname,
                AverageStars = g.Average(r => r.Stars),
                ReviewCount = g.Count()
            })
            .OrderByDescending(r => r.AverageStars)
            .ToArrayAsync();

        return grouped;
    }
}
