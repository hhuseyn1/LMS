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

public class StudentService(ApplicationDbContext context) : IStudentService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<Page<StudentModel>> GetStudentsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false)
    {
        take = Math.Clamp(take, 0, 30);

        if (take == 0)
            return new Page<StudentModel>();

        var query = _context.Students
            .Include(student => student.Group)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filterBy))
        {
            var parameter = Expression.Parameter(typeof(Student), "student");
            MemberExpression? memberExpression = null;

            if (typeof(Student).GetProperty(filterBy) is not null)
                memberExpression = Expression.Property(parameter, filterBy);

            if (memberExpression is not null)
            {
                MethodInfo likeMethod = typeof(DbFunctionsExtensions)
                    .GetMethod(nameof(DbFunctionsExtensions.Like),
                        BindingFlags.Public | BindingFlags.Static,
                        new[] { typeof(DbFunctions), typeof(string), typeof(string) })!;

                var likeMethodExpression = Expression.Call(
                    null,
                    likeMethod,
                    Expression.Constant(EF.Functions),
                    memberExpression,
                    Expression.Constant($"%{filterValue}%"));

                var expr = Expression.Lambda<Func<Student, bool>>(likeMethodExpression, parameter);

                query = query.Where(expr);
            }
        }

        var count = await query.CountAsync();

        if (!string.IsNullOrWhiteSpace(orderBy))
        {
            var parameter = Expression.Parameter(typeof(Student), "student");
            MemberExpression? memberExpression = null;

            if (typeof(Student).GetProperty(orderBy) is not null)
                memberExpression = Expression.Property(parameter, orderBy);

            if (memberExpression is not null)
            {
                var convertedMemberExpression = Expression.Convert(memberExpression, typeof(object));
                var expr = Expression.Lambda<Func<Student, object>>(convertedMemberExpression, parameter);

                query = isDescending
                    ? query.OrderByDescending(expr)
                    : query.OrderBy(expr);
            }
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

    public async Task<StudentModel> GetStudentByIdAsync(Guid studentId)
    {
        var student = await _context.Students
            .Include(student => student.Group)
            .AsNoTracking()
            .Where(student => student.Id == studentId)
            .Select(student => student.MapToModel())
            .FirstOrDefaultAsync();

        return student is null ? throw new StudentNotFoundException(studentId) : student;
    }

    public async Task CreateStudentAsync(CreateStudentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ParameterValidationException(nameof(request.Name));

        if (string.IsNullOrWhiteSpace(request.Surname))
            throw new ParameterValidationException(nameof(request.Surname));

        if (string.IsNullOrWhiteSpace(request.Email))
            throw new ParameterValidationException(nameof(request.Email));

        if (string.IsNullOrWhiteSpace(request.Password))
            throw new ParameterValidationException(nameof(request.Password));

        if (!request.GroupId.HasValue)
            throw new ParameterValidationException(nameof(request.GroupId));

        var group = await _context.Groups.FirstOrDefaultAsync(group => group.Id == request.GroupId.Value)
            ?? throw new GroupNotFoundException(request.GroupId.Value);

        var emailExists = await _context.AllUsers
            .AsNoTracking()
            .AnyAsync(user => user.Email == request.Email);

        if (emailExists)
            throw new StudentAlreadyExistsException(request.Email);

        var hashedPassword = PasswordHasher.HashPassword(request.Password);
        var newStudent = new Student(request.Name, request.Surname, request.Email, hashedPassword)
        {
            GroupId = request.GroupId.Value,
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

        var defaultGroup = await _context.Groups.FirstOrDefaultAsync(group => group.Name == "Default")
            ?? throw new GroupNotFoundException();

        student.GroupId = defaultGroup.Id;
        await _context.SaveChangesAsync();
    }
}