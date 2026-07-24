using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class AcademicLeaveService(ApplicationDbContext context) : IAcademicLeaveService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<AcademicLeaveModel[]> GetLeavesAsync(Guid studentId)
    {
        _ = await _context.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        return await _context.AcademicLeaves
            .AsNoTracking()
            .Where(a => a.StudentId == studentId)
            .OrderByDescending(a => a.StartDate)
            .Select(a => new AcademicLeaveModel
            {
                Id = a.Id,
                StudentId = a.StudentId,
                StartDate = a.StartDate,
                EndDate = a.EndDate,
                Reason = a.Reason,
                CreatedAt = a.Created
            })
            .ToArrayAsync();
    }

    public async Task<AcademicLeaveModel> GrantLeaveAsync(Guid studentId, GrantAcademicLeaveRequest request, Guid grantedById)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (student.IsOnAcademicLeave)
            throw new ParameterValidationException("StudentId", "This student is already on academic leave.");

        if (request.EndDate.HasValue && request.EndDate.Value <= request.StartDate)
            throw new ParameterValidationException("EndDate", "End date must be after the start date.");

        var leave = new AcademicLeave
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Reason = request.Reason,
            CreatedById = grantedById,
            Created = DateTime.UtcNow
        };

        student.IsOnAcademicLeave = true;
        _context.AcademicLeaves.Add(leave);
        await _context.SaveChangesAsync();

        await SyncAcademicLeaveFlagAsync(student);

        return new AcademicLeaveModel
        {
            Id = leave.Id,
            StudentId = leave.StudentId,
            StartDate = leave.StartDate,
            EndDate = leave.EndDate,
            Reason = leave.Reason,
            CreatedAt = leave.Created
        };
    }

    public async Task EndLeaveAsync(Guid studentId, Guid leaveId)
    {
        var leave = await _context.AcademicLeaves
            .Include(a => a.Student)
            .FirstOrDefaultAsync(a => a.Id == leaveId)
            ?? throw new AcademicLeaveNotFoundException(leaveId);

        if (leave.StudentId != studentId)
            throw new AcademicLeaveNotFoundException(leaveId);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        leave.EndDate = today;
        leave.Student.IsOnAcademicLeave = false;

        await _context.SaveChangesAsync();

        await SyncAcademicLeaveFlagAsync(leave.Student);
    }

    // Self-heals the denormalized Student.IsOnAcademicLeave flag against the actual open-leave
    // state (a leave with no end date, or one that ends in the future). Keeps the fast-path flag
    // in sync on every write even if a leave was created/ended outside this service. Cheap: one
    // AnyAsync, and a second SaveChanges only when the flag had actually drifted.
    private async Task SyncAcademicLeaveFlagAsync(Student student)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var actuallyOnLeave = await _context.AcademicLeaves
            .AnyAsync(a => a.StudentId == student.Id && (a.EndDate == null || a.EndDate > today));

        if (student.IsOnAcademicLeave != actuallyOnLeave)
        {
            student.IsOnAcademicLeave = actuallyOnLeave;
            await _context.SaveChangesAsync();
        }
    }
}
