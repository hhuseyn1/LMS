using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL;
using System.Linq.Expressions;
using System.Reflection;

namespace LMS.Infrastructure.Services;

public class GroupService(ApplicationDbContext context) : IGroupService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<Page<GroupModel>> GetGroupsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false)
    {
        take = Math.Clamp(take, 0, 30);

        if (take == 0)
            return new Page<GroupModel>();

        var query = _context.Groups
           .Include(group => group.Students)
           .Include(group => group.Teachers)
           .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filterBy))
        {
            ParameterExpression parameter = Expression.Parameter(typeof(Group), "group");
            MemberExpression? memberExpression = null;

            if (typeof(Group).GetProperty(filterBy) is not null)
                memberExpression = Expression.Property(parameter, filterBy);

            if (memberExpression is not null)
            {
                MethodInfo ilikeMethod = typeof(NpgsqlDbFunctionsExtensions)
                    .GetMethod(nameof(NpgsqlDbFunctionsExtensions.ILike),
                    BindingFlags.Public | BindingFlags.Static,
                    [typeof(DbFunctions), typeof(string), typeof(string)])!;

                MethodCallExpression ilikeMethodExpression = Expression.Call(null, ilikeMethod, Expression.Constant(EF.Functions), memberExpression, Expression.Constant($"%{filterValue}%"));
                var expr = Expression.Lambda<Func<Group, bool>>(ilikeMethodExpression, parameter);

                query = query.Where(expr);
            }
        }

        var count = await query.CountAsync();

        if (!string.IsNullOrWhiteSpace(orderBy))
        {
            ParameterExpression parameter = Expression.Parameter(typeof(Group), "group");
            MemberExpression? memberExpression = null;

            if (typeof(Group).GetProperty(orderBy) is not null)
                memberExpression = Expression.Property(parameter, orderBy);

            if (memberExpression is not null)
            {
                Expression convertedMemberExpression = Expression.Convert(memberExpression, typeof(object));
                var expr = Expression.Lambda<Func<Group, object>>(convertedMemberExpression, parameter);

                query = isDescending ? query.OrderByDescending(expr) : query.OrderBy(expr);
            }
        }

        var items = await query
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

    public async Task<GroupModel> GetGroupByIdAsync(Guid groupId)
    {
        var group = await _context.Groups
            .Include(group => group.Students)
            .Include(group => group.Teachers)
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
            .FirstOrDefaultAsync(student => student.Id == studentId) ?? throw new UserNotFoundException(studentId);

        if (student.GroupId is null || student.Group is null)
            throw new GroupNotFoundException();

        return student.Group.MapToModel();
    }

    public async Task<Page<GroupModel>> GetTeacherGroupsAsync(Guid teacherId, int skip = 0, int take = 15)
    {
        take = Math.Clamp(take, 0, 30);
        
        if (take == 0) 
            return new Page<GroupModel>();

        var query = _context.Groups
            .Include(group => group.Students)
            .Include(group => group.Teachers)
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
            .AsNoTracking()
            .Where(group => group.Id == groupId && group.Teachers.Any(teacher => teacher.Id == teacherId))
            .Select(group => group.MapToModel())
            .FirstOrDefaultAsync();

        return group ?? throw new GroupNotFoundException(groupId);
    }

    public async Task<Page<StudentModel>> GetGroupStudentsAsync(Guid groupId, int skip = 0, int take = 15, string? search = null, string? orderBy = null, bool isDescending = false)
    {
        if (take == 0)
            return new Page<StudentModel>();

        if (take > 30)
            take = 30;

        var groupExists = await _context.Groups.AnyAsync(group => group.Id == groupId);
        if (!groupExists)
            throw new GroupNotFoundException(groupId);

        var query = _context.Students
            .Include(student => student.Group)
            .AsNoTracking()
            .Where(student => student.GroupId == groupId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search}%";
            query = query.Where(student =>
                EF.Functions.ILike(student.Name, term) ||
                EF.Functions.ILike(student.Surname, term) ||
                EF.Functions.ILike(student.Email, term));
        }

        var count = await query.CountAsync();

        if (!string.IsNullOrWhiteSpace(orderBy))
        {
            var parameter = Expression.Parameter(typeof(Student), "student");

            if (typeof(Student).GetProperty(orderBy) is not null)
            {
                var memberExpression = Expression.Property(parameter, orderBy);
                var convertedMemberExpression = Expression.Convert(memberExpression, typeof(object));
                var expr = Expression.Lambda<Func<Student, object>>(convertedMemberExpression, parameter);

                query = isDescending
                    ? query.OrderByDescending(expr)
                    : query.OrderBy(expr);
            }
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

        var newGroup = new Group(request.Name);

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

        await _context.SaveChangesAsync();
    }

    public async Task DeleteGroupAsync(Guid groupId)
    {
        var group = await _context.Groups.FirstOrDefaultAsync(group => group.Id == groupId)
            ?? throw new GroupNotFoundException(groupId);

        _context.Groups.Remove(group);
        await _context.SaveChangesAsync();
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

    public async Task RemoveTeacherFromGroupAsync(Guid groupId, Guid teacherId)
    {
        var group = await _context.Groups
            .Include(group => group.Teachers)
            .FirstOrDefaultAsync(group => group.Id == groupId)
            ?? throw new GroupNotFoundException(groupId);

        var teacher = group.Teachers.FirstOrDefault(teacher => teacher.Id == teacherId);
        if (teacher is not null)
        {
            group.Teachers.Remove(teacher);
            await _context.SaveChangesAsync();
        }
    }

    public async Task UpdateGroupSettingsAsync(Guid groupId, UpdateGroupSettingsRequest request)
    {
        if (!request.IsDefault.HasValue && !request.MaxStudent.HasValue)
            throw new ParameterValidationException("At least one of IsDefault or MaxStudent must be provided.");

        if (request.MaxStudent.HasValue && request.MaxStudent.Value <= 0)
            throw new ParameterValidationException(nameof(request.MaxStudent));

        var group = await _context.Groups.FirstOrDefaultAsync(group => group.Id == groupId)
            ?? throw new GroupNotFoundException(groupId);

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

        await _context.SaveChangesAsync();
    }
}