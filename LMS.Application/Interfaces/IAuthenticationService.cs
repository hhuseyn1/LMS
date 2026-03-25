using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;

namespace LMS.Application.Interfaces;

public interface IAuthenticationService
{
    Task<TokenResponse> LoginAsync(LoginRequest request);
    Task<TokenResponse> RegisterAdminAsync(RegisterAdminRequest request);
    Task<TokenResponse> RegisterManagerAsync(RegisterManagerRequest request);
    Task<TokenResponse> RegisterTeacherAsync(RegisterTeacherRequest request);
    Task<TokenResponse> RegisterStudentAsync(RegisterStudentRequest request);
    Task ResetPasswordAsync(Guid userId, ResetPasswordRequest request, Guid currentUserId);
    Task<TokenResponse> RefreshAsync(RefreshRequest request);
    Task LogoutAsync(Guid sessionId);
    Task LogoutAllAsync(Guid userId);
}
