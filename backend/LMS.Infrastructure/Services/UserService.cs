using LMS.Application.Constants;
using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Application.Services;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace LMS.Infrastructure.Services;

public class UserService(
    ApplicationDbContext context,
    IFileStorageService fileStorage,
    IDistributedCache cache) : IUserService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IFileStorageService _fileStorage = fileStorage;
    private readonly IDistributedCache _cache = cache;

    public async Task<UserModel> GetUserAsync(Guid userId)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => user.MapToModel())
            .FirstOrDefaultAsync();

        return user ?? throw new UserNotFoundException(userId);
    }

    public async Task<UserProfileModel> GetUserProfileAsync(Guid userId)
    {
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(user => user.Id == userId)
            ?? throw new UserNotFoundException(userId);

        if (user.Role == Roles.Student)
        {
            var student = await _context.Students
                .AsNoTracking()
                .Include(student => student.Group)
                .FirstOrDefaultAsync(student => student.Id == userId)
                ?? throw new UserNotFoundException(userId);

            return student.MapToProfileModel();
        }

        if (user.Role == Roles.Teacher)
        {
            var teacher = await _context.Teachers
                .AsNoTracking()
                .Include(teacher => teacher.MyGroups)
                .FirstOrDefaultAsync(teacher => teacher.Id == userId)
                ?? throw new UserNotFoundException(userId);

            return teacher.MapToProfileModel();
        }

        return user.MapToProfileModel();
    }


    public async Task UpdateSelfProfileAsync(Guid userId, UpdateUserRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new UserNotFoundException(userId);

        if (!string.IsNullOrWhiteSpace(request.Name))
            user.Name = request.Name.Trim();

        if (!string.IsNullOrWhiteSpace(request.Surname))
            user.Surname = request.Surname.Trim();

        if (request.Patronymic is not null)
            user.Patronymic = string.IsNullOrWhiteSpace(request.Patronymic) ? null : request.Patronymic.Trim();

        if (request.PhoneNumber is not null)
            user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        await _context.SaveChangesAsync();
    }

    public async Task UploadProfilePhotoAsync(Guid userId, Stream photo, string fileName, long length)
    {
        var user = await _context.Users.FirstOrDefaultAsync(user => user.Id == userId)
            ?? throw new UserNotFoundException(userId);

        var validated = await ImageUploadHelper.ValidateAsync(photo, fileName, AppConstants.MaxPhotoBytes);

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var storedOriginalName = $"{userId}_{DateTime.UtcNow:yyyyMMddHHmmss}{extension}";

        var previousPhoto = user.PhotoUrl;

        user.PhotoUrl = await _fileStorage.SaveAsync(validated, "uploads/photos", storedOriginalName);
        await _context.SaveChangesAsync();

        if (!string.IsNullOrEmpty(previousPhoto))
            _fileStorage.Delete(previousPhoto);
    }

    public async Task DeleteProfilePhotoAsync(Guid userId)
    {
        var user = await _context.Users.FirstOrDefaultAsync(user => user.Id == userId)
            ?? throw new UserNotFoundException(userId);

        if (string.IsNullOrEmpty(user.PhotoUrl))
            return;

        if (!string.IsNullOrEmpty(user.PhotoUrl))
            _fileStorage.Delete(user.PhotoUrl);
        user.PhotoUrl = null;
        await _context.SaveChangesAsync();
    }


    public async Task<SessionModel[]> GetUserSessionsAsync(Guid userId)
    {
        return await _context.Sessions
            .AsNoTracking()
            .Where(session => session.UserId == userId)
            .OrderByDescending(session => session.Created)
            .Select(session => session.MapToModel())
            .ToArrayAsync();
    }

    public async Task DeleteSessionAsync(Guid sessionId)
    {
        var session = await _context.Sessions.FindAsync(sessionId)
            ?? throw new SessionNotFoundException(sessionId);

        _context.Sessions.Remove(session);
        await _context.SaveChangesAsync();

        await _cache.RemoveAsync(AppConstants.SessionCacheKey(sessionId));
    }

    public async Task DeleteUserSessionsAsync(Guid userId)
    {
        var sessionIds = await _context.Sessions
            .Where(session => session.UserId == userId)
            .Select(session => session.Id)
            .ToListAsync();

        await _context.Sessions
            .Where(session => session.UserId == userId)
            .ExecuteDeleteAsync();

        foreach (var id in sessionIds)
            await _cache.RemoveAsync(AppConstants.SessionCacheKey(id));
    }

    public async Task SetDisabledAsync(Guid userId, bool disabled, Guid callerId)
    {
        if (userId == callerId)
            throw new ParameterValidationException(nameof(userId), "You cannot disable or enable your own account.");

        var user = await _context.Users.FirstOrDefaultAsync(user => user.Id == userId)
            ?? throw new UserNotFoundException(userId);

        user.Disabled = disabled ? user.Disabled ?? DateTime.UtcNow : null;
        await _context.SaveChangesAsync();

        if (disabled)
            await DeleteUserSessionsAsync(userId);
    }
}