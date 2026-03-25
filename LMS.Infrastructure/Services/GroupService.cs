using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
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
           .Include(g => g.Students)
           .Include(g => g.Teachers)
           .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filterBy))
        {
            ParameterExpression parameter = Expression.Parameter(typeof(Group), "group");
            MemberExpression? memberExpression = null;

            if (typeof(Group).GetProperty(filterBy) is not null)
                memberExpression = Expression.Property(parameter, filterBy);

            if (memberExpression is not null)
            {
                MethodInfo likeMethod = typeof(DbFunctionsExtensions)
                    .GetMethod(nameof(DbFunctionsExtensions.Like),
                    BindingFlags.Public | BindingFlags.Static,
                    [typeof(DbFunctions), typeof(string), typeof(string)])!;

                MethodCallExpression likeMethodExpression = Expression.Call(null, likeMethod, Expression.Constant(EF.Functions), memberExpression, Expression.Constant($"%{filterValue}%"));
                var expr = Expression.Lambda<Func<Group, bool>>(likeMethodExpression, parameter);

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
            .Include(g => g.Teachers)
            .AsNoTracking()
            .Where(group => group.Id == groupId)
            .Select(group => group.MapToModel())
            .FirstOrDefaultAsync();

        return group ?? throw new GroupNotFoundException(groupId);
    }

    public async Task<GroupModel> GetGroupByStudentIdAsync(Guid studentId)
    {
        var student = await _context.Students
            .Include(s => s.Group)
            .ThenInclude(g => g.Students)
            .FirstOrDefaultAsync(s => s.Id == studentId) ?? throw new UserNotFoundException(studentId);

        if (student.Group is null)
            throw new GroupNotFoundException();

        return student.Group.MapToModel();
    }

    public async Task<Page<GroupModel>> GetTeacherGroupsAsync(Guid teacherId, int skip = 0, int take = 15)
    {
        take = Math.Clamp(take, 0, 30);
        
        if (take == 0) 
            return new Page<GroupModel>();

        var query = _context.Groups
            .Include(g => g.Students)
            .Include(g => g.Teachers)
            .AsNoTracking()
            .Where(g => g.Teachers.Any(t => t.Id == teacherId));

        var count = await query.CountAsync();

        var items = await query
            .OrderBy(g => g.Name)
            .Skip(skip)
            .Take(take)
            .Select(g => g.MapToModel())
            .ToArrayAsync();

        return new Page<GroupModel> { Count = count, Items = items };
    }

    public async Task<GroupModel> GetTeacherGroupByIdAsync(Guid teacherId, Guid groupId)
    {
        var group = await _context.Groups
            .Include(g => g.Students)
            .Include(g => g.Teachers)
            .AsNoTracking()
            .Where(g => g.Id == groupId && g.Teachers.Any(t => t.Id == teacherId))
            .Select(g => g.MapToModel())
            .FirstOrDefaultAsync();

        if (group is null)
            throw new GroupNotFoundException(groupId);

        return group;
    }

    public async Task<Page<StudentModel>> GetGroupStudentsAsync(Guid groupId, int skip = 0, int take = 15, string? search = null, string? orderBy = null, bool isDescending = false)
    {
        if (take == 0)
            return new Page<StudentModel>();

        if (take > 30)
            take = 30;

        var groupExists = await _context.Groups.AnyAsync(g => g.Id == groupId);
        if (!groupExists)
            throw new GroupNotFoundException(groupId);

        var query = _context.Students
            .Include(s => s.Group)
            .AsNoTracking()
            .Where(s => s.GroupId == groupId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search}%";
            query = query.Where(s =>
                EF.Functions.Like(s.Name, term) ||
                EF.Functions.Like(s.Surname, term) ||
                EF.Functions.Like(s.Email, term));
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
            query = query.OrderBy(s => s.Surname).ThenBy(s => s.Name);
        }

        var items = await query
            .Skip(skip)
            .Take(take)
            .Select(s => s.MapToModel())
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
            .Include(g => g.Teachers)
            .FirstOrDefaultAsync(g => g.Id == groupId)
            ?? throw new GroupNotFoundException(groupId);

        var teacher = await _context.Teachers.FirstOrDefaultAsync(t => t.Id == teacherId)
            ?? throw new TeacherNotFoundException(teacherId);

        if (!group.Teachers.Any(t => t.Id == teacherId))
        {
            group.Teachers.Add(teacher);
            await _context.SaveChangesAsync();
        }
    }

    public async Task RemoveTeacherFromGroupAsync(Guid groupId, Guid teacherId)
    {
        var group = await _context.Groups
            .Include(g => g.Teachers)
            .FirstOrDefaultAsync(g => g.Id == groupId)
            ?? throw new GroupNotFoundException(groupId);

        var teacher = group.Teachers.FirstOrDefault(t => t.Id == teacherId);
        if (teacher is not null)
        {
            group.Teachers.Remove(teacher);
            await _context.SaveChangesAsync();
        }
    }
}