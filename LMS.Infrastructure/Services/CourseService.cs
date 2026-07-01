using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class CourseService(ApplicationDbContext context) : ICourseService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<CourseModel[]> GetCoursesAsync()
    {
        return await _context.Courses
            .AsNoTracking()
            .OrderBy(course => course.Name)
            .Select(course => new CourseModel
            {
                Id = course.Id,
                Name = course.Name,
                Description = course.Description,
                IsActive = course.IsActive,
                GroupCount = course.Groups.Count,
                Created = BakuTimeConverter.ToBaku(course.Created)
            })
            .ToArrayAsync();
    }

    public async Task<CourseModel> GetCourseByIdAsync(Guid courseId)
    {
        return await _context.Courses
            .AsNoTracking()
            .Where(course => course.Id == courseId)
            .Select(course => new CourseModel
            {
                Id = course.Id,
                Name = course.Name,
                Description = course.Description,
                IsActive = course.IsActive,
                GroupCount = course.Groups.Count,
                Created = BakuTimeConverter.ToBaku(course.Created)
            })
            .FirstOrDefaultAsync()
            ?? throw new CourseNotFoundException(courseId);
    }

    public async Task CreateCourseAsync(CreateCourseRequest request)
    {
        var course = new Course(request.Name!)
        {
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim()
        };

        _context.Courses.Add(course);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateCourseAsync(Guid courseId, UpdateCourseRequest request)
    {
        var course = await _context.Courses.FirstOrDefaultAsync(course => course.Id == courseId)
            ?? throw new CourseNotFoundException(courseId);

        if (!string.IsNullOrWhiteSpace(request.Name))
            course.Name = request.Name;

        if (request.Description is not null)
            course.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();

        if (request.IsActive.HasValue)
            course.IsActive = request.IsActive.Value;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteCourseAsync(Guid courseId)
    {
        var course = await _context.Courses.FirstOrDefaultAsync(course => course.Id == courseId)
            ?? throw new CourseNotFoundException(courseId);

        var usedByTrack = await _context.TrackCourses.AnyAsync(trackCourse => trackCourse.CourseId == courseId);
        if (usedByTrack)
            throw new ParameterValidationException("courseId", "Cannot delete a course that is part of a track. Remove it from the track(s) first.");

        // Group.CourseId is SetNull on delete, so without this guard a course assigned to
        // groups would be deleted and those groups silently unlinked (breaking progress derivation).
        // IgnoreQueryFilters so soft-deleted groups that still reference the course are also protected.
        var assignedGroupCount = await _context.Groups
            .IgnoreQueryFilters()
            .CountAsync(group => group.CourseId == courseId);
        if (assignedGroupCount > 0)
            throw new ParameterValidationException("courseId",
                $"Cannot delete course: {assignedGroupCount} group(s) are currently assigned to it. Reassign those groups first.");

        _context.Courses.Remove(course);
        await _context.SaveChangesAsync();
    }
}
