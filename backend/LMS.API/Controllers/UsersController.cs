using LMS.Application.Interfaces;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.API.Configs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0")]
[Authorize]
public class UserController(IUserService userService) : BaseApiController
{
    private readonly IUserService _userService = userService;

    [HttpGet("Self")]
    public async Task<UserModel> GetSelfAsync()
    {
        return await _userService.GetUserAsync(GetUserId());
    }

    [HttpGet("Self/Profile")]
    public async Task<UserProfileModel> GetSelfProfileAsync()
    {
        return await _userService.GetUserProfileAsync(GetUserId());
    }

    [HttpPatch("Self/Profile")]
    public async Task UpdateSelfProfileAsync([FromBody] UpdateUserRequest request)
    {
        await _userService.UpdateSelfProfileAsync(GetUserId(), request);
    }

    [EnableRateLimiting(RateLimitPolicies.Uploads)]
    [HttpPost("Self/Profile/Photo:Upload")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task UploadProfilePhotoAsync(IFormFile? photo)
    {
        if (photo is null || photo.Length == 0)
            throw new ParameterValidationException(nameof(photo), "Choose an image to upload.");

        await using var stream = photo.OpenReadStream();
        await _userService.UploadProfilePhotoAsync(GetUserId(), stream, photo.FileName, photo.Length);
    }

    [HttpDelete("Self/Profile/Photo:Remove")]
    public async Task DeleteProfilePhotoAsync()
    {
        await _userService.DeleteProfilePhotoAsync(GetUserId());
    }

    [HttpPost("Logout")]
    public async Task LogoutAsync()
    {
        await _userService.DeleteSessionAsync(GetSessionId());
    }

    [HttpGet("Users/{userId}/Sessions")]
    [Authorize(Roles = "Admin")]
    public async Task<SessionModel[]> GetUserSessionsAsync(Guid userId)
    {
        return await _userService.GetUserSessionsAsync(userId);
    }

    [HttpPut("Users/{userId}/Disabled")]
    [Authorize(Roles = "Admin")]
    public async Task SetUserDisabledAsync(Guid userId, [FromBody] SetUserDisabledRequest request)
    {
        await _userService.SetDisabledAsync(userId, request.Disabled!.Value, GetUserId());
    }

    [HttpDelete("Sessions/{sessionId}")]
    [Authorize(Roles = "Admin")]
    public async Task DeleteSessionAsync(Guid sessionId)
    {
        await _userService.DeleteSessionAsync(sessionId);
    }
}