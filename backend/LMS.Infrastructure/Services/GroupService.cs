using LMS.Application.Constants;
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

public class GroupService(
    ApplicationDbContext context,
    IAccessService accessService) : IGroupService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IAccessService _accessService = accessService;

    public async Task<Page<GroupModel>> GetGroupsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false, Guid? facultyId = null)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);

        if (take == 0)
            return new Page<GroupModel>();

        var query = _context.Groups
           .Include(group => group.Students)
           .Include(group => group.Teachers)
           .Include(group => group.Faculty)
           .Include(group => group.Course)
           .AsNoTracking()
           .ApplyILikeFilter(filterBy, filterValue, QueryFields.Group);

        if (facultyId.HasValue)
            query = query.Where(g => g.FacultyId == facultyId.Value);

        var count = await query.CountAsync();

        var items = await query
            .ApplyOrderBy(orderBy, isDescending, QueryFields.Group)
            .Skip(skip)
            .Take(take)
            .Select(group => group.MapToModel())
            .ToArrayAsync();

        return new Page<GroupModel>
        {
            Count = count,
            Items = items
        };
    }

    public async Task<GroupModel> GetGroupByIdAsync(Guid groupId, Guid callerId, Roles callerRole)
    {
        await _accessService.EnsureGroupAccessAsync(groupId, callerId, callerRole);

        var group = await _context.Groups
            .Include(group => group.Students)
            .Include(group => group.Teachers)
            .Include(group => group.Faculty)
            .Include(group => group.Course)
            .AsNoTracking()
            .Where(group => group.Id == groupId)
            .Select(group => group.MapToModel())
            .FirstOrDefaultAsync();

        return group ?? throw new GroupNotFoundException(groupId);
    }

    public async Task<GroupModel> GetGroupByStudentIdAsync(Guid studentId)
    {
        var student = await _context.Students
            .Include(student => student.Group!)
            .ThenInclude(group => group.Students)
            .Include(student => student.Group!)
            .ThenInclude(group => group.Faculty)
            .Include(student => student.Group!)
            .ThenInclude(group => group.Course)
            .FirstOrDefaultAsync(student => student.Id == studentId) ?? throw new UserNotFoundException(studentId);

        if (student.GroupId is null || student.Group is null)
            throw new GroupNotFoundException();

        var group = student.Group.MapToModel();

        group.Students = student.Group.Students?
            .Select(peer => new StudentModel
            {
                Id = peer.Id,
                Name = peer.Name,
                Surname = peer.Surname,
                Patronymic = peer.Patronymic,
                PhotoUrl = peer.PhotoUrl,
                GroupId = peer.GroupId
            })
            .ToList() ?? [];

        return group;
    }

    public async Task<Page<GroupModel>> GetTeacherGroupsAsync(Guid teacherId, int skip = 0, int take = 15)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);

        if (take == 0)
            return new Page<GroupModel>();

        var query = _context.Groups
            .Include(group => group.Students)
            .Include(group => group.Teachers)
            .Include(group => group.Faculty)
            .Include(group => group.Course)
            .AsNoTracking()
            .Where(group => group.Teachers.Any(teacher => teacher.Id == teacherId));

        var count = await query.CountAsync();

        var items = await query
            .OrderBy(group => group.Name)
            .Skip(skip)
            .Take(take)
            .Select(group => group.MapToModel())
            .ToArrayAsync();

        return new Page<GroupModel> { Count = count, Items = items };
    }

    public async Task<GroupModel> GetTeacherGroupByIdAsync(Guid teacherId, Guid groupId)
    {
        var group = await _context.Groups
            .Include(group => group.Students)
            .Include(group => group.Teachers)
            .Include(group => group.Faculty)
            .Include(group => group.Course)
            .AsNoTracking()
            .Where(group => group.Id == groupId && group.Teachers.Any(teacher => teacher.Id == teacherId))
            .Select(group => group.MapToModel())
            .FirstOrDefaultAsync();

        return group ?? throw new GroupNotFoundException(groupId);
    }

    public async Task<Page<StudentModel>> GetGroupStudentsAsync(Guid groupId, Guid callerId, Roles callerRole, int skip = 0, int take = 15, string? search = null, string? orderBy = null, bool isDescending = false)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);

        if (take == 0)
            return new Page<StudentModel>();

        await _accessService.EnsureGroupAccessAsync(groupId, callerId, callerRole);

        var groupExists = await _context.Groups.AnyAsync(group => group.Id == groupId);
        if (!groupExists)
            throw new GroupNotFoundException(groupId);

        var query = _context.Students
            .Include(student => student.Group)
            .AsNoTracking()
            .Where(student => student.GroupId == groupId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{QueryableExtensions.EscapeLikePattern(search)}%";
            query = query.Where(student =>
                EF.Functions.ILike(student.Name, term) ||
                EF.Functions.ILike(student.Surname, term) ||
                EF.Functions.ILike(student.Email, term));
        }

        var count = await query.CountAsync();

        if (!string.IsNullOrWhiteSpace(orderBy))
        {
            query = query.ApplyOrderBy(orderBy, isDescending, QueryFields.Person);
        }
        else
        {
            query = query.OrderBy(student => student.Surname).ThenBy(student => student.Name);
        }

        var items = await query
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

    public async Task CreateGroupAsync(CreateGroupRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ParameterValidationException(nameof(request.Name));

        var group = await _context.Groups.AsNoTracking().FirstOrDefaultAsync(group => group.Name == request.Name);

        if (group is not null)
            throw new GroupAlreadyExistsException(request.Name);

        var newGroup = new Group(request.Name)
        {
            FacultyId = request.FacultyId
        };

        _context.Groups.Add(newGroup);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateGroupAsync(Guid groupId, UpdateGroupRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ParameterValidationException(nameof(request.Name));

        var group = await _context.Groups.FirstOrDefaultAsync(group => group.Id == groupId)
            ?? throw new GroupNotFoundException(groupId);

        group.Name = request.Name;

        if (request.FacultyId.HasValue)
            group.FacultyId = request.FacultyId.Value;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteGroupAsync(Guid groupId)
    {
        // The same lock as assigning a student, so nobody can join while the checks run.
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireScheduleLocksAsync(groupId: groupId);

        var group = await _context.Groups.FirstOrDefaultAsync(group => group.Id == groupId)
            ?? throw new GroupNotFoundException(groupId);

        if (group.IsDefault)
            throw new ParameterValidationException("Choose another default group before deleting this one.");

        if (await _context.Students.AnyAsync(student => student.GroupId == groupId))
            throw new ParameterValidationException("Move the students to another group before deleting this one.");

        var hasLessons = await _context.Lessons
            .AnyAsync(lesson => lesson.GroupId == groupId);

        var hasHomeworkSubmissions = await _context.HomeworkSubmissions
            .AnyAsync(submission => submission.Homework!.GroupId == groupId);

        var hasExamSubmissions = await _context.ExamSubmissions
            .AnyAsync(submission => submission.Exam!.GroupId == groupId);

        if (hasLessons || hasHomeworkSubmissions || hasExamSubmissions)
            throw new ParameterValidationException(
                "Group has academic history and cannot be deleted. Archive it instead.");

        group.IsDeleted = true;
        group.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task AddTeacherToGroupAsync(Guid groupId, Guid teacherId)
    {
        var group = await _context.Groups
            .Include(group => group.Teachers)
            .FirstOrDefaultAsync(group => group.Id == groupId)
            ?? throw new GroupNotFoundException(groupId);

        var teacher = await _context.Teachers.FirstOrDefaultAsync(teacher => teacher.Id == teacherId)
            ?? throw new TeacherNotFoundException(teacherId);

        if (!group.Teachers.Any(teacher => teacher.Id == teacherId))
        {
            group.Teachers.Add(teacher);
            await _context.SaveChangesAsync();
        }
    }

    public async Task RemoveTeacherFromGroupAsync(Guid groupId, Guid teacherId, Guid? replacementTeacherId = null)
    {
        var group = await _context.Groups
            .Include(group => group.Teachers)
            .FirstOrDefaultAsync(group => group.Id == groupId)
            ?? throw new GroupNotFoundException(groupId);

        var teacher = group.Teachers.FirstOrDefault(teacher => teacher.Id == teacherId);
        if (teacher is null)
            return;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var hasUpcomingLessons = await _context.Lessons
            .AnyAsync(lesson => lesson.GroupId == groupId
                && lesson.MainTeacherId == teacherId
                && lesson.Date >= today);

        var hasActiveRules = await _context.GroupScheduleRules
            .AnyAsync(rule => rule.GroupId == groupId
                && rule.MainTeacherId == teacherId);

        if (hasUpcomingLessons || hasActiveRules)
        {
            if (replacementTeacherId is null)
                throw new TeacherHasActiveLessonsException(teacherId);

            bool replacementInGroup = group.Teachers.Any(t => t.Id == replacementTeacherId.Value);
            if (!replacementInGroup)
                throw new TeacherNotFoundException(replacementTeacherId.Value);

            await _context.Lessons
                .Where(lesson => lesson.GroupId == groupId
                    && lesson.MainTeacherId == teacherId
                    && lesson.Date >= today)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.MainTeacherId, replacementTeacherId.Value));

            await _context.GroupScheduleRules
                .Where(rule => rule.GroupId == groupId && rule.MainTeacherId == teacherId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.MainTeacherId, replacementTeacherId.Value));
        }

        group.Teachers.Remove(teacher);
        await _context.SaveChangesAsync();
    }

    public async Task EnsureTeacherInGroupAsync(Guid teacherId, Guid groupId)
    {
        bool alreadyInGroup = await _context.Groups
            .Where(group => group.Id == groupId)
            .SelectMany(group => group.Teachers)
            .AnyAsync(teacher => teacher.Id == teacherId);

        if (alreadyInGroup)
            return;

        var group = await _context.Groups.FirstOrDefaultAsync(group => group.Id == groupId)
                    ?? throw new GroupNotFoundException(groupId);

        var teacher = await _context.Teachers
            .Include(teacher => teacher.MyGroups)
            .FirstOrDefaultAsync(teacher => teacher.Id == teacherId)
            ?? throw new TeacherNotFoundException(teacherId);

        teacher.MyGroups.Add(group);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateGroupSettingsAsync(Guid groupId, UpdateGroupSettingsRequest request)
    {
        if (!request.IsDefault.HasValue && !request.MaxStudent.HasValue && !request.FacultyId.HasValue && !request.CourseId.HasValue
            && !request.ClearFacultyId && !request.ClearCourseId)
            throw new ParameterValidationException("At least one of IsDefault, MaxStudent, FacultyId, or CourseId must be provided.");

        if (request.MaxStudent.HasValue && request.MaxStudent.Value <= 0)
            throw new ParameterValidationException("MaxStudent must be greater than zero.");

        if (request.MaxStudent.HasValue && request.MaxStudent.Value > AppConstants.MaxGroupCapacity)
            throw new ParameterValidationException($"MaxStudent cannot exceed {AppConstants.MaxGroupCapacity}.");

        var group = await _context.Groups.FirstOrDefaultAsync(group => group.Id == groupId)
            ?? throw new GroupNotFoundException(groupId);

        if (request.MaxStudent.HasValue)
        {
            var currentStudentCount = await _context.Students
                .CountAsync(student => student.GroupId == groupId);

            if (request.MaxStudent.Value < currentStudentCount)
            {
                throw new ParameterValidationException($"Max student count cannot less than actual group student count.");
            }
        }

        if (request.IsDefault.HasValue && request.IsDefault.Value)
        {
            await _context.Groups
                .Where(group => group.IsDefault && group.Id != groupId)
                .ExecuteUpdateAsync(setPropertyCalls => setPropertyCalls.SetProperty(group => group.IsDefault, false));
        }

        if (request.IsDefault.HasValue)
            group.IsDefault = request.IsDefault.Value;

        if (request.MaxStudent.HasValue)
            group.MaxStudent = request.MaxStudent.Value;

        if (request.ClearFacultyId)
            group.FacultyId = null;
        else if (request.FacultyId.HasValue)
            group.FacultyId = request.FacultyId.Value;

        if (request.ClearCourseId)
            group.CourseId = null;
        else if (request.CourseId.HasValue)
            group.CourseId = request.CourseId.Value;

        await _context.SaveChangesAsync();
    }
}
