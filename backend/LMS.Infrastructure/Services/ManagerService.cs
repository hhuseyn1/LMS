using LMS.Application.Constants;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class ManagerService(
    ApplicationDbContext context,
    IPasswordService passwordService,
    IUserService userService) : IManagerService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IPasswordService _passwordService = passwordService;
    private readonly IUserService _users = userService;

    public async Task<Page<ManagerModel>> GetManagersAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);

        if (take == 0)
            return new Page<ManagerModel>();

        var query = _context.Managers
            .AsNoTracking()
            .ApplyILikeFilter(filterBy, filterValue, QueryFields.Person);

        var count = await query.CountAsync();

        var items = await query
            .ApplyOrderBy(orderBy, isDescending, QueryFields.Person)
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

        return manager ?? throw new ManagerNotFoundException(managerId);
    }

    public async Task CreateManagerAsync(CreateManagerRequest request)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireEmailLockAsync(request.Email!);

        if (await _context.WithEmail(request.Email!).AnyAsync())
            throw new ManagerAlreadyExistsException(request.Email!);

        var hashedPassword = _passwordService.HashPassword(request.Password!);
        var newManager = new Manager(request.Name!, request.Surname!, UserEmailExtensions.NormalizeEmail(request.Email!), hashedPassword)
        {
            Patronymic = string.IsNullOrWhiteSpace(request.Patronymic) ? null : request.Patronymic.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim()
        };

        _context.Managers.Add(newManager);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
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

        await _context.SaveChangesAsync();
    }

    public async Task DeleteManagerAsync(Guid managerId)
    {
        var manager = await _context.Managers.FirstOrDefaultAsync(manager => manager.Id == managerId)
            ?? throw new ManagerNotFoundException(managerId);

        var hasExams = await _context.Exams.AnyAsync(exam => exam.CreatedByUserId == managerId);
        if (hasExams)
            throw new ParameterValidationException("managerId",
                "Cannot delete a manager who has created exams; reassign or remove those exams first.");

        _context.Managers.Remove(manager);
        await _context.SaveChangesAsync();
        await _users.DeleteUserSessionsAsync(managerId);
    }
}