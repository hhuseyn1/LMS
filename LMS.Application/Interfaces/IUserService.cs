using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Http;

namespace LMS.Application.Interfaces;

public interface IUserService
{
    Task<UserModel> GetUserAsync(Guid userId);
    Task<UserProfileModel> GetUserProfileAsync(Guid userId);
    Task UploadProfilePhotoAsync(Guid userId, IFormFile photo);
    Task DeleteProfilePhotoAsync(Guid userId);
    Task<SessionModel[]> GetUserSessionsAsync(Guid userId);
    Task DeleteSessionAsync(Guid sessionId);
    Task DeleteUserSessionsAsync(Guid userId);
}
