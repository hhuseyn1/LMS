using LMS.Application.Constants;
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

public class TeacherService(
    ApplicationDbContext context,
    IPasswordService passwordService) : ITeacherService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IPasswordService _passwordService = passwordService;

    public async Task<Page<TeacherModel>> GetTeachersAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);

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

        var items = await query
            .ApplyOrderBy(orderBy, isDescending)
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
        var emailExists = await _context.Users
            .AsNoTracking()
            .AnyAsync(user => user.Email == request.Email);

        if (emailExists)
            throw new TeacherAlreadyExistsException(request.Email!);

        string hashedPassword = _passwordService.HashPassword(request.Password!);
        var newTeacher = new Teacher(request.Name!, request.Surname!, request.Email!, hashedPassword)
        {
            Patronymic = string.IsNullOrWhiteSpace(request.Patronymic) ? null : request.Patronymic.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim()
        };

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
        var teacher = await _context.Teachers.FirstOrDefaultAsync(teacher => teacher.Id == teacherId)
            ?? throw new TeacherNotFoundException(teacherId);

        // Every relationship pointing at a Teacher is Restrict, so a raw delete would throw an
        // opaque DbUpdateException. Check each referrer up front and return a clear message
        // listing exactly what must be resolved first.
        var blockers = new List<string>();

        if (await _context.Lessons.AnyAsync(l => l.MainTeacherId == teacherId || l.SubstituteTeacherId == teacherId))
            blockers.Add("lessons (main or substitute teacher)");
        if (await _context.GroupScheduleRules.AnyAsync(r => r.MainTeacherId == teacherId))
            blockers.Add("group schedule rules");
        if (await _context.Homeworks.AnyAsync(h => h.CreatedByTeacherId == teacherId))
            blockers.Add("authored homeworks");
        if (await _context.ExamSubmissions.AnyAsync(s => s.GradedByTeacherId == teacherId))
            blockers.Add("graded exam submissions");
        if (await _context.HomeworkSubmissions.AnyAsync(s => s.GradedByTeacherId == teacherId))
            blockers.Add("graded homework submissions");
        if (await _context.StudentComments.AnyAsync(c => c.TeacherId == teacherId))
            blockers.Add("student comments");
        if (await _context.TeacherReviews.AnyAsync(r => r.TeacherId == teacherId))
            blockers.Add("teacher reviews");

        if (blockers.Count > 0)
            throw new ParameterValidationException("teacherId",
                $"Cannot delete this teacher; resolve the following references first: {string.Join(", ", blockers)}.");

        _context.Teachers.Remove(teacher);
        await _context.SaveChangesAsync();
    }
}