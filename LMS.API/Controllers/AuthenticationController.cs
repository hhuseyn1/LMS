using LMS.Application.Interfaces;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LMS.API.Configs;
using Microsoft.AspNetCore.RateLimiting;

namespace LMS.API.Controllers;

[Route("Api/V1.0")]
public class AuthenticationController(IAuthenticationService authenticationService) : BaseApiController
{
    private readonly IAuthenticationService _authenticationService = authenticationService;

    [HttpPost("Login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<TokenResponse> LoginAsync(LoginRequest request)
    {
        return await _authenticationService.LoginAsync(request, HttpContext.Connection.RemoteIpAddress?.ToString());
    }

    [HttpPost("Register/Admin")]
    [Authorize(Roles = "Admin")]
    public async Task<TokenResponse> RegisterAdminAsync(RegisterAdminRequest request)
    {
        return await _authenticationService.RegisterAdminAsync(request);
    }

    [HttpPost("{userId}:Reset-password")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task ResetPasswordAsync(Guid userId, [FromBody] ResetPasswordRequest request)
    {
        await _authenticationService.ResetPasswordAsync(userId, request, GetUserId());
    }

    [HttpPost("Self/Password:Change")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task ChangePasswordAsync([FromBody] ChangePasswordRequest request)
    {
        await _authenticationService.ChangePasswordAsync(GetUserId(), GetSessionId(), request);
    }

    [HttpPost("Refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Refresh)]
    public async Task<TokenResponse> RefreshAsync(RefreshRequest request)
    {
        return await _authenticationService.RefreshAsync(request);
    }
}