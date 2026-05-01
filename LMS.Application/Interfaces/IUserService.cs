using LMS.Domain.Models;

namespace LMS.Application.Interfaces;

public interface IUserService
{
    Task<UserModel> GetUserAsync(Guid userId);
    Task<UserProfileModel> GetUserProfileAsync(Guid userId);
    Task UploadProfilePhotoAsync(Guid userId, Stream photo, string fileName, long length);
    Task DeleteProfilePhotoAsync(Guid userId);
    Task<SessionModel[]> GetUserSessionsAsync(Guid userId);
    Task DeleteSessionAsync(Guid sessionId);
    Task DeleteUserSessionsAsync(Guid userId);
}
