using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Http;

namespace LMS.Application.Interfaces;

public interface IUserService
{
    Task<UserModel> GetUserAsync(Guid userId);
    Task<UserProfileModel> GetUserProfileAsync(Guid userId);
    Task<UserModel?> GetUserByEmailAsync(string email);
    Task UpdateUserAsync(Guid userId, UpdateUserRequest request);
    Task UploadProfilePhotoAsync(Guid userId, IFormFile photo);
    Task DeleteProfilePhotoAsync(Guid userId);
    Task DisableUserAsync(Guid userId);
    Task EnableUserAsync(Guid userId);
    Task<SessionModel[]> GetUserSessionsAsync(Guid userId);
    Task DeleteSessionAsync(Guid sessionId);
    Task DeleteUserSessionsAsync(Guid userId);
    Task<List<UserModel>> GetAllUsersAsync();
    Task<List<UserModel>> GetUsersByRoleAsync(Roles role);
    Task<List<StudentModel>> GetStudentsAsync();
    Task<List<TeacherModel>> GetTeachersAsync();
}
