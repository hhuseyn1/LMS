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

public class ManagerService(ApplicationDbContext context) : IManagerService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<Page<ManagerModel>> GetManagersAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false)
    {
        take = Math.Clamp(take, 0, 30);

        if (take == 0)
            return new Page<ManagerModel>();

        var query = _context.Managers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filterBy))
        {
            ParameterExpression parameter = Expression.Parameter(typeof(Manager), "manager");
            MemberExpression? memberExpression = null;

            if (typeof(Manager).GetProperty(filterBy) is not null)
                memberExpression = Expression.Property(parameter, filterBy);

            if (memberExpression is not null)
            {
                MethodInfo likeMethod = typeof(DbFunctionsExtensions)
                    .GetMethod(nameof(DbFunctionsExtensions.Like),
                    BindingFlags.Public | BindingFlags.Static,
                    [typeof(DbFunctions), typeof(string), typeof(string)])!;

                MethodCallExpression likeMethodExpression = Expression.Call(null, likeMethod, Expression.Constant(EF.Functions), memberExpression, Expression.Constant($"%{filterValue}%"));
                var expr = Expression.Lambda<Func<Manager, bool>>(likeMethodExpression, parameter);

                query = query.Where(expr);
            }
        }

        var count = await query.CountAsync();

        if (!string.IsNullOrWhiteSpace(orderBy))
        {
            ParameterExpression parameter = Expression.Parameter(typeof(Manager), "manager");
            MemberExpression? memberExpression = null;

            if (typeof(Manager).GetProperty(orderBy) is not null)
                memberExpression = Expression.Property(parameter, orderBy);

            if (memberExpression is not null)
            {
                Expression convertedMemberExpression = Expression.Convert(memberExpression, typeof(object));
                var expr = Expression.Lambda<Func<Manager, object>>(convertedMemberExpression, parameter);

                query = isDescending ? query.OrderByDescending(expr) : query.OrderBy(expr);
            }
        }

        var items = await query
            .Skip(skip)
            .Take(take)
            .Select(manager => manager.MapToModel())
            .ToArrayAsync();

        return new Page<ManagerModel>
        {
            Count = count,
            Items = items
        };
    }

    public async Task<ManagerModel> GetManagerByIdAsync(Guid managerId)
    {
        var manager = await _context.Managers
            .AsNoTracking()
            .Where(manager => manager.Id == managerId)
            .Select(manager => manager.MapToModel())
            .FirstOrDefaultAsync();

        return manager is null ? throw new ManagerNotFoundException(managerId) : manager;
    }

    public async Task CreateManagerAsync(CreateManagerRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ParameterValidationException(nameof(request.Name));

        if (string.IsNullOrWhiteSpace(request.Surname))
            throw new ParameterValidationException(nameof(request.Surname));

        if (string.IsNullOrWhiteSpace(request.Email))
            throw new ParameterValidationException(nameof(request.Email));

        if (string.IsNullOrWhiteSpace(request.Password))
            throw new ParameterValidationException(nameof(request.Password));

        var emailExists = await _context.AllUsers
            .AsNoTracking()
            .AnyAsync(user => user.Email == request.Email);

        if (emailExists)
            throw new ManagerAlreadyExistsException(request.Email);

        var hashedPassword = PasswordHasher.HashPassword(request.Password);
        var newManager = new Manager(request.Name, request.Surname, request.Email, hashedPassword);

        _context.Managers.Add(newManager);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateManagerAsync(Guid managerId, UpdateManagerRequest request)
    {
        var manager = await _context.Managers.FirstOrDefaultAsync(manager => manager.Id == managerId)
            ?? throw new ManagerNotFoundException(managerId);

        if (!string.IsNullOrWhiteSpace(request.Name))
            manager.Name = request.Name;

        if (!string.IsNullOrWhiteSpace(request.Surname))
            manager.Surname = request.Surname;

        if (!string.IsNullOrWhiteSpace(request.Patronymic))
            manager.Patronymic = request.Patronymic;

        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
            manager.PhoneNumber = request.PhoneNumber;

        _context.Managers.Update(manager);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteManagerAsync(Guid managerId)
    {
        var manager = await _context.Managers.FirstOrDefaultAsync(manager => manager.Id == managerId)
            ?? throw new ManagerNotFoundException(managerId);

        _context.Managers.Remove(manager);
        await _context.SaveChangesAsync();
    }
}