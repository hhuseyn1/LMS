using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace LMS.Infrastructure.Services;

public class UserService(ApplicationDbContext context) : IUserService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<UserModel> GetUserAsync(Guid userId)
    {
        var user = await _context.AllUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new UserNotFoundException(userId);

        return user.MapToModel();
    }

    public async Task<UserProfileModel> GetUserProfileAsync(Guid userId)
    {
        var user = await _context.AllUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new UserNotFoundException(userId);

        return await MapToProfileAsync(user);
    }

    public async Task<UserModel?> GetUserByEmailAsync(string email)
    {
        var user = await _context.AllUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email);

        return user?.MapToModel();
    }

    public async Task UpdateUserAsync(Guid userId, UpdateUserRequest request)
    {
        var user = await _context.AllUsers.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new UserNotFoundException(userId);

        if (!string.IsNullOrWhiteSpace(request.Name))
            user.Name = request.Name;

        if (!string.IsNullOrWhiteSpace(request.Surname))
            user.Surname = request.Surname;

        if (request.Patronymic is not null)
            user.Patronymic = request.Patronymic;

        if (request.PhoneNumber is not null)
            user.PhoneNumber = request.PhoneNumber;

        await _context.SaveChangesAsync();
    }

    public async Task UploadProfilePhotoAsync(Guid userId, IFormFile photo)
    {
        var user = await _context.AllUsers.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new UserNotFoundException(userId);

        var fileName = photo.FileName;
        var photoStream = photo.OpenReadStream();

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
            throw new ValidationException("Yalnız JPG, PNG və WEBP formatları dəstəklənir.");

        const long maxSize = 5 * 1024 * 1024;
        if (photoStream.Length > maxSize)
            throw new ValidationException("Şəkil ölçüsü 5MB-dan böyük ola bilməz.");

        var uniqueFileName = $"{userId}_{DateTime.UtcNow:yyyyMMddHHmmss}{extension}";

        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "photos");

        if (!Directory.Exists(uploadsFolder))
            Directory.CreateDirectory(uploadsFolder);

        if (!string.IsNullOrEmpty(user.PhotoUrl))
        {
            var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", user.PhotoUrl.TrimStart('/'));
            if (File.Exists(oldFilePath))
                File.Delete(oldFilePath);
        }

        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        await using var fileStream = new FileStream(filePath, FileMode.Create);
        await photoStream.CopyToAsync(fileStream);

        var photoUrl = $"/uploads/photos/{uniqueFileName}";

        user.PhotoUrl = photoUrl;
        await _context.SaveChangesAsync();
    }

    public async Task DeleteProfilePhotoAsync(Guid userId)
    {
        var user = await _context.AllUsers.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new UserNotFoundException(userId);

        if (string.IsNullOrEmpty(user.PhotoUrl))
            return;

        var fileName = Path.GetFileName(user.PhotoUrl);
        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "photos");
        var filePath = Path.Combine(uploadsFolder, fileName);

        if (File.Exists(filePath))
            File.Delete(filePath);

        user.PhotoUrl = null;
        await _context.SaveChangesAsync();
    }

    public async Task DisableUserAsync(Guid userId)
    {
        var user = await _context.AllUsers.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new UserNotFoundException(userId);

        user.Disabled = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await DeleteUserSessionsAsync(userId);
    }

    public async Task EnableUserAsync(Guid userId)
    {
        var user = await _context.AllUsers.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new UserNotFoundException(userId);

        user.Disabled = null;
        await _context.SaveChangesAsync();
    }

    public async Task<SessionModel[]> GetUserSessionsAsync(Guid userId)
    {
        return await _context.Sessions
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.Created)
            .Select(x => new SessionModel
            {
                Id = x.Id,
                Created = x.Created,
                Expires = x.Expires,
                Refreshed = x.Refreshed
            })
            .ToArrayAsync();
    }

    public async Task DeleteSessionAsync(Guid sessionId)
    {
        var session = await _context.Sessions.FindAsync(sessionId)
            ?? throw new SessionNotFoundException(sessionId);

        _context.Sessions.Remove(session);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteUserSessionsAsync(Guid userId)
    {
        await _context.Sessions
            .Where(s => s.UserId == userId)
            .ExecuteDeleteAsync();
    }

    public async Task<List<UserModel>> GetAllUsersAsync()
    {
        var users = await _context.AllUsers
            .AsNoTracking()
            .OrderBy(u => u.Name)
            .ThenBy(u => u.Surname)
            .ToListAsync();

        return users.Select(u => u.MapToModel()).ToList();
    }

    public async Task<List<UserModel>> GetUsersByRoleAsync(Roles role)
    {
        var users = await _context.AllUsers
            .AsNoTracking()
            .Where(u => u.Role == role)
            .OrderBy(u => u.Name)
            .ThenBy(u => u.Surname)
            .ToListAsync();

        return users.Select(u => u.MapToModel()).ToList();
    }

    public async Task<List<StudentModel>> GetStudentsAsync()
    {
        return await _context.Students
            .AsNoTracking()
            .Include(s => s.Group)
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Surname)
            .Select(s => new StudentModel
            {
                Id = s.Id,
                Name = s.Name,
                Surname = s.Surname,
                Patronymic = s.Patronymic,
                Email = s.Email,
                PhoneNumber = s.PhoneNumber,
                GroupId = s.GroupId,
                GroupName = s.Group != null ? s.Group.Name : "",
                Created = s.Created,
                Disabled = s.Disabled
            })
            .ToListAsync();
    }

    public async Task<List<TeacherModel>> GetTeachersAsync()
    {
        return await _context.Teachers
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .ThenBy(t => t.Surname)
            .Select(t => new TeacherModel
            {
                Id = t.Id,
                Name = t.Name,
                Surname = t.Surname,
                Patronymic = t.Patronymic,
                Email = t.Email,
                Password = null,
                PhoneNumber = t.PhoneNumber,
                Created = t.Created
            })
            .ToListAsync();
    }

    private async Task<UserProfileModel> MapToProfileAsync(User user)
    {
        var profile = new UserProfileModel
        {
            Id = user.Id,
            Name = user.Name,
            Surname = user.Surname,
            Patronymic = user.Patronymic,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            PhotoUrl = user.PhotoUrl,
            Role = user.Role,
            Disabled = user.Disabled
        };

        switch (user.Role)
        {
            case Roles.Student:
                var student = await _context.Students
                    .AsNoTracking()
                    .Include(s => s.Group)
                    .FirstOrDefaultAsync(s => s.Id == user.Id);

                if (student is not null)
                {
                    profile.GroupId = student.GroupId;
                    profile.GroupName = student.Group?.Name;
                }
                break;

            case Roles.Teacher:
                var teacher = await _context.Teachers
                    .AsNoTracking()
                    .Include(t => t.MyGroups)
                    .FirstOrDefaultAsync(t => t.Id == user.Id);

                if (teacher is not null)
                {
                    profile.TeachingGroups = teacher.MyGroups
                        .Select(g => new GroupShortModel
                        {
                            Id = g.Id,
                            Name = g.Name
                        })
                        .ToList();
                }
                break;
        }

        return profile;
    }
}