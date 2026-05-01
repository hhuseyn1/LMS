using LMS.Application.Interfaces;
using LMS.Application.Settings;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LMS.Infrastructure.Services;

public class StudentService(
    ApplicationDbContext context,
    IPasswordService passwordService,
    IOptionsSnapshot<PaginationSettings> paginationOptions) : IStudentService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IPasswordService _passwordService = passwordService;
    private readonly PaginationSettings _pagination = paginationOptions.Value;

    public async Task<Page<StudentModel>> GetStudentsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false)
    {
        take = Math.Clamp(take, 0, _pagination.MaxPageSize);

        if (take == 0)
            return new Page<StudentModel>();

        var query = _context.Students
            .Include(student => student.Group)
            .AsNoTracking()
            .ApplyILikeFilter(filterBy, filterValue);

        var count = await query.CountAsync();

        var items = await query
            .ApplyOrderBy(orderBy, isDescending)
            .Skip(skip)
            .Take(take)
            .Select(student => student.MapToModel())
            .ToArrayAsync();

        return new Page<StudentModel>
        {
            Count = count,
            Items = items
        };
    }

    public async Task<StudentModel> GetStudentByIdAsync(Guid studentId)
    {
        var student = await _context.Students
            .Include(student => student.Group)
            .AsNoTracking()
            .Where(student => student.Id == studentId)
            .Select(student => student.MapToModel())
            .FirstOrDefaultAsync();

        return student ?? throw new StudentNotFoundException(studentId);
    }

    public async Task<StudentModel[]> GetMyStudentsAsync(Guid teacherUserId)
    {
        var teacherExists = await _context.Teachers
            .AsNoTracking()
            .AnyAsync(teacher => teacher.Id == teacherUserId);

        if (!teacherExists)
            throw new TeacherNotFoundException(teacherUserId);

        var groupIds = await _context.Groups
            .AsNoTracking()
            .Where(group => group.Teachers.Any(teacher => teacher.Id == teacherUserId))
            .Select(group => group.Id)
            .ToListAsync();

        return await _context.Students
            .AsNoTracking()
            .Include(student => student.Group)
            .Where(student => student.GroupId != null && groupIds.Contains(student.GroupId.Value))
            .OrderBy(student => student.Surname)
            .ThenBy(student => student.Name)
            .Select(student => student.MapToModel())
            .ToArrayAsync();
    }

    public async Task CreateStudentAsync(CreateStudentRequest request)
    {
        var group = await ResolveTargetGroupForNewStudentAsync(request.GroupId);

        var emailExists = await _context.Users
            .AsNoTracking()
            .AnyAsync(user => user.Email == request.Email);

        if (emailExists)
            throw new StudentAlreadyExistsException(request.Email!);

        var hashedPassword = _passwordService.HashPassword(request.Password!);
        var newStudent = new Student(request.Name!, request.Surname!, request.Email!, hashedPassword)
        {
            GroupId = group.Id,
            Group = group
        };

        _context.Students.Add(newStudent);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateStudentAsync(Guid studentId, UpdateStudentRequest request)
    {
        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (!string.IsNullOrWhiteSpace(request.Name))
            student.Name = request.Name;

        if (!string.IsNullOrWhiteSpace(request.Surname))
            student.Surname = request.Surname;

        if (!string.IsNullOrWhiteSpace(request.Patronymic))
            student.Patronymic = request.Patronymic;

        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
            student.PhoneNumber = request.PhoneNumber;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteStudentAsync(Guid studentId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        _context.Students.Remove(student);
        await _context.SaveChangesAsync();
    }

    public async Task AssignStudentToGroupAsync(Guid studentId, Guid groupId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var group = await _context.Groups.FirstOrDefaultAsync(group => group.Id == groupId)
            ?? throw new GroupNotFoundException(groupId);

        student.GroupId = groupId;
        await _context.SaveChangesAsync();
    }

    public async Task RemoveStudentFromGroupAsync(Guid studentId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var defaultGroup = await EnsureDefaultGroupWithCapacityAsync();
        student.GroupId = defaultGroup.Id;
        await _context.SaveChangesAsync();
    }

    public async Task<Guid> GetDefaultGroupIdForNewEnrollmentAsync()
    {
        var group = await EnsureDefaultGroupWithCapacityAsync();
        return group.Id;
    }

    public async Task RecordGraduationAsync(Guid studentId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(dbStudent => dbStudent.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        if (student.GraduatedAt.HasValue)
            throw new GraduationAlreadyRecordedException();

        student.GraduatedAt = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
        await _context.SaveChangesAsync();
    }

    private async Task<Group> ResolveTargetGroupForNewStudentAsync(Guid? requestedGroupId)
    {
        if (requestedGroupId.HasValue)
        {
            return await _context.Groups.FirstOrDefaultAsync(group => group.Id == requestedGroupId.Value)
                ?? throw new GroupNotFoundException(requestedGroupId.Value);
        }

        return await EnsureDefaultGroupWithCapacityAsync();
    }

    private async Task<Group> EnsureDefaultGroupWithCapacityAsync()
    {
        var current = await _context.Groups
            .Where(group => group.IsDefault)
            .OrderBy(group => group.Created)
            .FirstOrDefaultAsync();

        if (current is null)
            throw new GroupNotFoundException();

        var count = await _context.Students.CountAsync(student => student.GroupId == current.Id);
        if (count < current.MaxStudent)
            return current;

        current.IsDefault = false;
        var next = new Group($"Default {DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours):yyyyMMdd-HHmmss}")
        {
            IsDefault = true,
            MaxStudent = current.MaxStudent
        };
        _context.Groups.Add(next);
        await _context.SaveChangesAsync();
        return next;
    }
}
