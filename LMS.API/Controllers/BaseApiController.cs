using FluentValidation;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;

namespace LMS.API.Controllers;

[ApiController]
public class BaseApiController : ControllerBase
{
    [NonAction]
    protected Guid GetUserId()
    {
        var claimedUserId = User.Claims.FirstOrDefault(claim => claim.Type == JwtRegisteredClaimNames.Sub)?.Value;

        return Guid.TryParse(claimedUserId, out Guid userId) ? userId : throw new UnauthorizedAccessException();
    }

    [NonAction]
    protected Roles GetUserRole()
    {
        var claimedUserRole = User.Claims.FirstOrDefault(claim => claim.Type == "role")?.Value;

        return Enum.TryParse(claimedUserRole, out Roles userRole) ? userRole : throw new UnauthorizedAccessException();
    }

    [NonAction]
    protected string GetUserLocale()
    {
        var claimedUserLocale = User.Claims.FirstOrDefault(claim => claim.Type == JwtRegisteredClaimNames.Locale)?.Value;

        return string.IsNullOrWhiteSpace(claimedUserLocale) ? throw new UnauthorizedAccessException() : claimedUserLocale;
    }

    [NonAction]
    protected Guid GetSessionId()
    {
        var claimedSessionId = User.Claims.FirstOrDefault(claim => claim.Type == JwtRegisteredClaimNames.Sid)?.Value;

        return Guid.TryParse(claimedSessionId, out Guid sessionId) ? sessionId : throw new UnauthorizedAccessException();
    }

    /// <summary>
    /// Runs a validator by hand. Automatic validation only covers action parameters, so
    /// requests that a controller builds itself (from multipart forms, for example)
    /// have to be validated here before they reach a service.
    /// </summary>
    [NonAction]
    protected static async Task ValidateAsync<T>(IValidator<T> validator, T request)
    {
        var result = await validator.ValidateAsync(request);
        if (!result.IsValid)
            throw new ParameterValidationException(result.Errors[0].PropertyName, result.Errors[0].ErrorMessage);
    }
}
