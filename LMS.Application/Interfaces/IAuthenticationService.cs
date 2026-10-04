using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;

namespace LMS.Application.Interfaces;

public interface IAuthenticationService
{
    Task<TokenResponse> LoginAsync(LoginRequest request, string? clientIp = null);
    Task<TokenResponse> RegisterAdminAsync(RegisterAdminRequest request);
    Task ResetPasswordAsync(Guid userId, ResetPasswordRequest request, Guid currentUserId);
    Task<TokenResponse> RefreshAsync(RefreshRequest request);
    Task ChangePasswordAsync(Guid userId, Guid currentSessionId, ChangePasswordRequest request);
    Task LogoutAllAsync(Guid userId);
}
