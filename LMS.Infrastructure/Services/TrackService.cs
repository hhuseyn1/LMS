using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class TrackService(ApplicationDbContext context) : ITrackService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<TrackModel[]> GetTracksAsync()
    {
        return await _context.Tracks
            .AsNoTracking()
            .OrderBy(track => track.Name)
            .Select(track => new TrackModel
            {
                Id = track.Id,
                Name = track.Name,
                Description = track.Description,
                IsActive = track.IsActive,
                Created = BakuTimeConverter.ToBaku(track.Created),
                Courses = track.Courses
                    .OrderBy(trackCourse => trackCourse.Order)
                    .Select(trackCourse => new TrackCourseItemModel
                    {
                        CourseId = trackCourse.CourseId,
                        CourseName = trackCourse.Course.Name,
                        Order = trackCourse.Order
                    })
                    .ToArray()
            })
            .ToArrayAsync();
    }

    public async Task<TrackModel> GetTrackByIdAsync(Guid trackId)
    {
        return await _context.Tracks
            .AsNoTracking()
            .Where(track => track.Id == trackId)
            .Select(track => new TrackModel
            {
                Id = track.Id,
                Name = track.Name,
                Description = track.Description,
                IsActive = track.IsActive,
                Created = BakuTimeConverter.ToBaku(track.Created),
                Courses = track.Courses
                    .OrderBy(trackCourse => trackCourse.Order)
                    .Select(trackCourse => new TrackCourseItemModel
                    {
                        CourseId = trackCourse.CourseId,
                        CourseName = trackCourse.Course.Name,
                        Order = trackCourse.Order
                    })
                    .ToArray()
            })
            .FirstOrDefaultAsync()
            ?? throw new TrackNotFoundException(trackId);
    }

    public async Task CreateTrackAsync(CreateTrackRequest request)
    {
        await EnsureCoursesExistAsync(request.CourseIds);

        var track = new Track(request.Name!)
        {
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Courses = BuildOrderedCourses(request.CourseIds)
        };

        _context.Tracks.Add(track);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateTrackAsync(Guid trackId, UpdateTrackRequest request)
    {
        var track = await _context.Tracks
            .Include(track => track.Courses)
            .FirstOrDefaultAsync(track => track.Id == trackId)
            ?? throw new TrackNotFoundException(trackId);

        await EnsureCoursesExistAsync(request.CourseIds);

        if (!string.IsNullOrWhiteSpace(request.Name))
            track.Name = request.Name;

        if (request.Description is not null)
            track.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();

        if (request.IsActive.HasValue)
            track.IsActive = request.IsActive.Value;

        // Replace the ordered course sequence wholesale. The old rows must be DELETEd and
        // committed before the new ones are INSERTed, otherwise reused (TrackId, Order)
        // values collide with the unique index UX_TrackCourses_TrackId_Order within a single
        // batch (EF Core does not guarantee delete-before-insert ordering for such rows).
        // Two SaveChanges inside one transaction keep this atomic.
        await using var transaction = await _context.Database.BeginTransactionAsync();

        _context.TrackCourses.RemoveRange(track.Courses);
        await _context.SaveChangesAsync();

        var newCourses = BuildOrderedCourses(request.CourseIds);
        foreach (var trackCourse in newCourses)
            trackCourse.TrackId = trackId;

        _context.TrackCourses.AddRange(newCourses);
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();
    }

    public async Task DeleteTrackAsync(Guid trackId)
    {
        var track = await _context.Tracks.FirstOrDefaultAsync(track => track.Id == trackId)
            ?? throw new TrackNotFoundException(trackId);

        // The StudentTrackEnrollment -> Track FK is Restrict, so deleting a track with active
        // enrollments would surface as a raw DbUpdateException (HTTP 500). Guard it with a clean
        // 400, mirroring the course-in-use guard in CourseService.DeleteAsync.
        var enrolledCount = await _context.StudentTrackEnrollments.CountAsync(enrollment => enrollment.TrackId == trackId);
        if (enrolledCount > 0)
            throw new ParameterValidationException("trackId",
                $"Cannot delete track: {enrolledCount} student(s) are currently enrolled. Unenroll them first.");

        _context.Tracks.Remove(track);
        await _context.SaveChangesAsync();
    }

    private static List<TrackCourse> BuildOrderedCourses(Guid[] courseIds) =>
        courseIds
            .Select((courseId, index) => new TrackCourse
            {
                Id = Guid.NewGuid(),
                CourseId = courseId,
                Order = index + 1,
                Created = DateTime.UtcNow
            })
            .ToList();

    private async Task EnsureCoursesExistAsync(Guid[] courseIds)
    {
        if (courseIds.Length == 0)
            return;

        var distinctIds = courseIds.Distinct().ToArray();
        var existingCount = await _context.Courses.CountAsync(course => distinctIds.Contains(course.Id));

        if (existingCount != distinctIds.Length)
            throw new ParameterValidationException("CourseIds", "One or more selected courses do not exist.");
    }
}
