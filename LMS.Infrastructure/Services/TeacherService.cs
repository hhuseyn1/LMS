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

public class TeacherService(ApplicationDbContext context) : ITeacherService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<Page<TeacherModel>> GetTeachersAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false)
    {
        take = Math.Clamp(take, 0, 30);

        if (take == 0)
            return new Page<TeacherModel>();

        var query = _context.Teachers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filterValue))
        {
            var pattern = $"%{filterValue}%";

            if (string.Equals(filterBy, "Email", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(teacher => EF.Functions.ILike(teacher.Email, pattern));
            }
            else if (string.IsNullOrWhiteSpace(filterBy) ||
                     string.Equals(filterBy, "Name", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(filterBy, "Surname", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(teacher =>
                    EF.Functions.ILike(teacher.Name, pattern) ||
                    EF.Functions.ILike(teacher.Surname, pattern));
            }
            else if (!string.IsNullOrWhiteSpace(filterBy) && typeof(Teacher).GetProperty(filterBy) is not null)
            {
                ParameterExpression parameter = Expression.Parameter(typeof(Teacher), "teacher");
                MemberExpression? memberExpression = Expression.Property(parameter, filterBy);

                MethodInfo ilikeMethod = typeof(NpgsqlDbFunctionsExtensions)
                    .GetMethod(nameof(NpgsqlDbFunctionsExtensions.ILike),
                    BindingFlags.Public | BindingFlags.Static,
                    [typeof(DbFunctions), typeof(string), typeof(string)])!;

                MethodCallExpression ilikeMethodExpression = Expression.Call(null, ilikeMethod, Expression.Constant(EF.Functions), memberExpression, Expression.Constant(pattern));
                var expr = Expression.Lambda<Func<Teacher, bool>>(ilikeMethodExpression, parameter);

                query = query.Where(expr);
            }
        }

        var count = await query.CountAsync();

        if (!string.IsNullOrWhiteSpace(orderBy))
        {
            ParameterExpression parameter = Expression.Parameter(typeof(Teacher), "teacher");
            MemberExpression? memberExpression = null;

            if (typeof(Teacher).GetProperty(orderBy) is not null)
                memberExpression = Expression.Property(parameter, orderBy);

            if (memberExpression is not null)
            {
                Expression convertedMemberExpression = Expression.Convert(memberExpression, typeof(object));
                var expr = Expression.Lambda<Func<Teacher, object>>(convertedMemberExpression, parameter);

                query = isDescending ? query.OrderByDescending(expr) : query.OrderBy(expr);
            }
        }

        var items = await query
            .Skip(skip)
            .Take(take)
            .Select(teacher => teacher.MapToModel())
            .ToArrayAsync();

        return new Page<TeacherModel>
        {
            Count = count,
            Items = items
        };
    }

    public async Task<TeacherModel> GetTeacherByIdAsync(Guid teacherId)
    {
        var teacher = await _context.Teachers
            .AsNoTracking()
            .Where(teacher => teacher.Id == teacherId)
            .Select(teacher => teacher.MapToModel())
            .FirstOrDefaultAsync();

        return teacher ?? throw new TeacherNotFoundException(teacherId);
    }

    public async Task CreateTeacherAsync(CreateTeacherRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ParameterValidationException(nameof(request.Name));

        if (string.IsNullOrWhiteSpace(request.Surname))
            throw new ParameterValidationException(nameof(request.Surname));

        if (string.IsNullOrWhiteSpace(request.Password))
            throw new ParameterValidationException(nameof(request.Password));

        if (string.IsNullOrWhiteSpace(request.Email))
            throw new ParameterValidationException(nameof(request.Email));

        var emailExists = await _context.AllUsers
            .AsNoTracking()
            .AnyAsync(user => user.Email == request.Email);

        if (emailExists)
            throw new TeacherAlreadyExistsException(request.Email);

        string hashedPassword = PasswordHasher.HashPassword(request.Password);
        var newTeacher = new Teacher(request.Name, request.Surname, request.Email, hashedPassword);

        _context.Teachers.Add(newTeacher);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateTeacherAsync(Guid teacherId, UpdateTeacherRequest request)
    {
        var teacher = await _context.Teachers.FirstOrDefaultAsync(teacher => teacher.Id == teacherId)
            ?? throw new TeacherNotFoundException(teacherId);

        if (!string.IsNullOrWhiteSpace(request.Name))
            teacher.Name = request.Name;

        if (!string.IsNullOrWhiteSpace(request.Surname))
            teacher.Surname = request.Surname;

        if (!string.IsNullOrWhiteSpace(request.Patronymic))
            teacher.Patronymic = request.Patronymic;

        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
            teacher.PhoneNumber = request.PhoneNumber;

        await _context.SaveChangesAsync();
    }

    public async Task UpdateProfileAsync(Guid teacherUserId, UpdateTeacherProfileRequest request)
    {
        var teacher = await _context.Teachers.FirstOrDefaultAsync(teacher => teacher.Id == teacherUserId)
            ?? throw new TeacherNotFoundException(teacherUserId);

        if (request.Patronymic is not null)
            teacher.Patronymic = string.IsNullOrWhiteSpace(request.Patronymic) ? null : request.Patronymic.Trim();

        if (request.PhoneNumber is not null)
            teacher.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        await _context.SaveChangesAsync();
    }

    public async Task DeleteTeacherAsync(Guid teacherId)
    {
        var teacher = await _context.Teachers.FirstOrDefaultAsync(teacher => teacher.Id == teacherId);

        if (teacher is null)
            throw new TeacherNotFoundException(teacherId);

        _context.Teachers.Remove(teacher);
        await _context.SaveChangesAsync();
    }
}