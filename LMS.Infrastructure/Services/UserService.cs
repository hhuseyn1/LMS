using LMS.Application.Interfaces;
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
            .Where(user => user.Id == userId)
            .Select(user => user.MapToModel())
            .FirstOrDefaultAsync();

        return user ?? throw new UserNotFoundException(userId);
    }

    public async Task<UserProfileModel> GetUserProfileAsync(Guid userId)
    {
        var user = await _context.AllUsers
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

    public async Task UpdateUserAsync(Guid userId, UpdateUserRequest request)
    {
        var user = await _context.AllUsers.FirstOrDefaultAsync(user => user.Id == userId)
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
        var user = await _context.AllUsers.FirstOrDefaultAsync(user => user.Id == userId)
            ?? throw new UserNotFoundException(userId);

        var fileName = photo.FileName;
        var photoStream = photo.OpenReadStream();

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
            throw new ValidationException("Only JPG, PNG, and WebP formats are supported.");

        const long maxSize = 5 * 1024 * 1024;
        if (photoStream.Length > maxSize)
            throw new ValidationException("Image size cannot exceed 5 MB.");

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
        var user = await _context.AllUsers.FirstOrDefaultAsync(user => user.Id == userId)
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
        var user = await _context.AllUsers.FirstOrDefaultAsync(user => user.Id == userId)
            ?? throw new UserNotFoundException(userId);

        user.Disabled = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await DeleteUserSessionsAsync(userId);
    }

    public async Task EnableUserAsync(Guid userId)
    {
        var user = await _context.AllUsers.FirstOrDefaultAsync(user => user.Id == userId)
            ?? throw new UserNotFoundException(userId);

        user.Disabled = null;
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
    }

    public async Task DeleteUserSessionsAsync(Guid userId)
    {
        await _context.Sessions
            .Where(session => session.UserId == userId)
            .ExecuteDeleteAsync();
    }

    public async Task<List<UserModel>> GetAllUsersAsync()
    {
        return await _context.AllUsers
            .AsNoTracking()
            .OrderBy(user => user.Name)
            .ThenBy(user => user.Surname)
            .Select(user => user.MapToModel())
            .ToListAsync();
    }

    public async Task<List<UserModel>> GetUsersByRoleAsync(Roles role)
    {
        return await _context.AllUsers
            .AsNoTracking()
            .Where(user => user.Role == role)
            .OrderBy(user => user.Name)
            .ThenBy(user => user.Surname)
            .Select(user => user.MapToModel())
            .ToListAsync();
    }

    public async Task<List<StudentModel>> GetStudentsAsync()
    {
        return await _context.Students
            .AsNoTracking()
            .Include(student => student.Group)
            .OrderBy(student => student.Name)
            .ThenBy(student => student.Surname)
            .Select(student => student.MapToModel())
            .ToListAsync();
    }

    public async Task<List<TeacherModel>> GetTeachersAsync()
    {
        return await _context.Teachers
            .AsNoTracking()
            .OrderBy(teacher => teacher.Name)
            .ThenBy(teacher => teacher.Surname)
            .Select(teacher => teacher.MapToModel())
            .ToListAsync();
    }
}