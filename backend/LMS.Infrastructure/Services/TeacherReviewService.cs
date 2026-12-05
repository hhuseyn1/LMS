using LMS.Application.Constants;
using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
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
            .Where(l => HasLessonEnded(l, today, nowTime) && !alreadyReviewedLessonIds.Contains(l.Id))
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

    private static bool HasLessonEnded(Lesson lesson, DateOnly today, TimeSpan nowTime) =>
        lesson.Date < today || (lesson.Date == today && (lesson.StartTime + lesson.Duration) < nowTime);

    private static Guid GetActualTeacherId(Lesson lesson) =>
        lesson.SubstituteTeacherId ?? lesson.MainTeacherId;

    public async Task SubmitAsync(SubmitTeacherReviewRequest request, Guid studentId)
    {
        if (request.Stars < 1 || request.Stars > 5)
            throw new ParameterValidationException("Stars", "Rating must be between 1 and 5.");

        var student = await _context.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var lesson = await _context.Lessons.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == request.LessonId)
            ?? throw new ParameterValidationException("LessonId", "Lesson not found.");

        if (student.GroupId is null || lesson.GroupId != student.GroupId.Value)
            throw new ForbiddenException();

        if (request.TeacherId != GetActualTeacherId(lesson))
            throw new ParameterValidationException("TeacherId", "This teacher did not conduct the selected lesson.");

        var bakuNow = BakuTimeConverter.ToBaku(DateTime.UtcNow);
        if (!HasLessonEnded(lesson, DateOnly.FromDateTime(bakuNow), bakuNow.TimeOfDay))
            throw new ParameterValidationException("LessonId", "You can only review a lesson after it has ended.");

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
                catch { }
            }
        }
    }

    public async Task<Page<TeacherReviewModel>> GetAllAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);

        if (take == 0)
            return new Page<TeacherReviewModel>();

        var query = _context.TeacherReviews
            .AsNoTracking()
            .Include(r => r.Teacher)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filterValue) &&
            (string.IsNullOrWhiteSpace(filterBy) || string.Equals(filterBy, "TeacherName", StringComparison.OrdinalIgnoreCase)))
        {
            var pattern = $"%{QueryableExtensions.EscapeLikePattern(filterValue)}%";
            query = query.Where(r => EF.Functions.ILike(r.Teacher.Name + " " + r.Teacher.Surname, pattern));
        }

        var count = await query.CountAsync();

        query = orderBy switch
        {
            "Stars" => isDescending ? query.OrderByDescending(r => r.Stars) : query.OrderBy(r => r.Stars),
            "TeacherName" => isDescending
                ? query.OrderByDescending(r => r.Teacher.Name).ThenByDescending(r => r.Teacher.Surname)
                : query.OrderBy(r => r.Teacher.Name).ThenBy(r => r.Teacher.Surname),
            "CreatedAt" or "Created" => isDescending ? query.OrderByDescending(r => r.Created) : query.OrderBy(r => r.Created),
            _ => query.OrderByDescending(r => r.Created)
        };

        var items = await query
            .Skip(skip)
            .Take(take)
            .Select(r => new TeacherReviewModel
            {
                Id = r.Id,
                TeacherName = r.Teacher.Name + " " + r.Teacher.Surname,
                Stars = r.Stars,
                Comment = r.Comment,
                CreatedAt = BakuTimeConverter.ToBaku(r.Created)
            })
            .ToArrayAsync();

        return new Page<TeacherReviewModel>
        {
            Count = count,
            Items = items
        };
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
