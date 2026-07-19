using LMS.Application.Constants;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace LMS.Infrastructure.Services;

public class AuthenticationService(
    ApplicationDbContext context,
    IOptions<AuthenticationSettings> authOptions,
    IPasswordService passwordService,
    IDistributedCache cache) : IAuthenticationService
{
    private readonly ApplicationDbContext _context = context;
    private readonly AuthenticationSettings _settings = authOptions.Value;
    private readonly IPasswordService _passwordService = passwordService;
    private readonly IDistributedCache _cache = cache;

    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public async Task<TokenResponse> LoginAsync(LoginRequest request)
    {
        var lockoutKey = LockoutKey(request.Email!);
        var (failCount, lockedUntil) = ParseLockout(await _cache.GetStringAsync(lockoutKey));

        if (lockedUntil > DateTime.UtcNow)
            throw new TooManyRequestsException();

        var user = await _context.Users
            .FirstOrDefaultAsync(user => user.Email == request.Email);

        if (user is null || user.Disabled.HasValue)
        {
            await RegisterFailedAttemptAsync(lockoutKey, failCount);
            throw new UnauthorizedAccessException();
        }

        var isPasswordValid = _passwordService.VerifyPassword(user.Password, request.Password!);
        if (!isPasswordValid)
        {
            await RegisterFailedAttemptAsync(lockoutKey, failCount);
            throw new UnauthorizedAccessException();
        }

        await _cache.RemoveAsync(lockoutKey);

        // Credentials are valid; a frozen student is locked out with a clear message.
        if (user is Student { IsFrozen: true })
            throw new AccountFrozenException();

        // Opportunistically upgrade legacy password hashes to the current format.
        if (_passwordService.NeedsRehash(user.Password))
        {
            user.Password = _passwordService.HashPassword(request.Password!);
            await _context.SaveChangesAsync();
        }

        return await CreateNewSessionAsync(user);
    }

    public async Task<TokenResponse> RegisterAdminAsync(RegisterAdminRequest request)
    {
        await ValidateRegisterRequestAsync(request);

        var hashedPassword = _passwordService.HashPassword(request.Password);
        var newAdmin = new Admin(request.Name, request.Surname, request.Email, hashedPassword);

        _context.Admins.Add(newAdmin);
        await _context.SaveChangesAsync();

        return await CreateNewSessionAsync(newAdmin);
    }

    public async Task ResetPasswordAsync(Guid userId, ResetPasswordRequest request, Guid currentUserId)
    {
        if (userId == Guid.Empty)
            throw new ParameterValidationException(nameof(userId));

        var currentUser = await _context.Users
            .FirstOrDefaultAsync(user => user.Id == currentUserId);

        if (currentUser is null)
            throw new UserNotFoundException(currentUserId);

        var targetUser = await _context.Users
            .FirstOrDefaultAsync(user => user.Id == userId);

        if (targetUser is null)
            throw new UserNotFoundException(userId);

        ValidateResetPermission(currentUser, targetUser);

        targetUser.Password = _passwordService.HashPassword(request.NewPassword!);

        await _context.SaveChangesAsync();
        await LogoutAllAsync(targetUser.Id);
    }

    private static void ValidateResetPermission(User currentUser, User targetUser)
    {
        if (currentUser.Role == Roles.Admin)
            return;

        if (currentUser.Role == Roles.Manager)
        {
            if (targetUser.Role == Roles.Student || targetUser.Role == Roles.Teacher)
                return;

            throw new ForbiddenException();
        }

        throw new ForbiddenException();
    }

    public async Task<TokenResponse> RefreshAsync(RefreshRequest request)
    {
        var accessPrincipal = GetPrincipalFromToken(request.AccessToken!);
        var refreshPrincipal = GetPrincipalFromToken(request.RefreshToken!);

        if (accessPrincipal is null || refreshPrincipal is null)
            throw new UnauthorizedAccessException();

        var accessSub = accessPrincipal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                     ?? accessPrincipal.FindFirst("sub")?.Value
                     ?? accessPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        var refreshSub = refreshPrincipal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                      ?? refreshPrincipal.FindFirst("sub")?.Value
                      ?? refreshPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(accessSub) ||
            string.IsNullOrWhiteSpace(refreshSub) ||
            !string.Equals(accessSub, refreshSub, StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException();
        }

        var sidClaim = refreshPrincipal.FindFirst(JwtRegisteredClaimNames.Sid)?.Value;
        if (!Guid.TryParse(sidClaim, out var sessionId))
            throw new UnauthorizedAccessException();

        var session = await _context.Sessions
            .FirstOrDefaultAsync(session => session.Id == sessionId);

        if (session is null || session.Expires < DateTime.UtcNow)
            throw new UnauthorizedAccessException();

        var refreshJti = refreshPrincipal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        if (!Guid.TryParse(refreshJti, out var refreshTokenId) ||
            refreshTokenId != session.RefreshTokenId)
        {
            throw new UnauthorizedAccessException();
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(user => user.Id == session.UserId);

        if (user is null || user.Disabled.HasValue)
            throw new UnauthorizedAccessException();

        // End active sessions for a student frozen after they logged in.
        if (user is Student { IsFrozen: true })
            throw new AccountFrozenException();

        session.AccessTokenId = Guid.NewGuid();
        session.RefreshTokenId = Guid.NewGuid();
        session.Refreshed = DateTime.UtcNow;
        // Slide the session forward on every refresh so an actively-used session never
        // hits the absolute expiry mid-use; only genuine inactivity lets it lapse.
        session.Expires = DateTime.UtcNow.AddDays(_settings.RefreshTokenExpiresInDays);

        await _context.SaveChangesAsync();

        return CreateSessionTokens(user, session);
    }

    public async Task LogoutAllAsync(Guid userId)
    {
        var sessionIds = await _context.Sessions
            .Where(session => session.UserId == userId)
            .Select(session => session.Id)
            .ToListAsync();

        await _context.Sessions.Where(session => session.UserId == userId).ExecuteDeleteAsync();

        foreach (var id in sessionIds)
            await _cache.RemoveAsync(AppConstants.SessionCacheKey(id));
    }

    private async Task RegisterFailedAttemptAsync(string lockoutKey, int failCount)
    {
        var newCount = failCount + 1;
        var newLockedUntil = newCount >= MaxFailedAttempts
            ? DateTime.UtcNow.Add(LockoutDuration)
            : DateTime.MinValue;

        await _cache.SetStringAsync(lockoutKey, SerializeLockout(newCount, newLockedUntil),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = LockoutDuration });
    }

    private static string LockoutKey(string email) => $"lockout:{email.ToLowerInvariant()}";

    private static (int Count, DateTime LockedUntil) ParseLockout(string? data)
    {
        if (string.IsNullOrEmpty(data))
            return (0, DateTime.MinValue);

        var parts = data.Split(':');
        if (parts.Length == 2 && int.TryParse(parts[0], out var count) && long.TryParse(parts[1], out var ticks))
            return (count, new DateTime(ticks, DateTimeKind.Utc));

        return (0, DateTime.MinValue);
    }

    private static string SerializeLockout(int count, DateTime lockedUntil) => $"{count}:{lockedUntil.Ticks}";

    private async Task ValidateRegisterRequestAsync(RegisterRequestBase request)
    {
        var emailExists = await _context.Users.AnyAsync(user => user.Email == request.Email);

        if (emailExists)
            throw new UserAlreadyExistsException(request.Email);
    }

    private async Task<TokenResponse> CreateNewSessionAsync(User user)
    {
        var session = new Session
        {
            UserId = user.Id,
            AccessTokenId = Guid.NewGuid(),
            RefreshTokenId = Guid.NewGuid(),
            Expires = DateTime.UtcNow.AddDays(_settings.RefreshTokenExpiresInDays)
        };

        _context.Sessions.Add(session);
        await _context.SaveChangesAsync();

        return CreateSessionTokens(user, session);
    }

    private TokenResponse CreateSessionTokens(User user, Session session)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SigningKey!));

        var accessClaims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("role", user.Role.ToString()),
            new Claim(JwtRegisteredClaimNames.Sid, session.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, session.AccessTokenId.ToString()),
        };

        var refreshClaims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Sid, session.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, session.RefreshTokenId.ToString()),
        };

        var accessTokenExpires = DateTime.UtcNow.AddMinutes(_settings.AccessTokenExpiresInMinutes);

        var accessJwt = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: accessClaims,
            expires: accessTokenExpires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );

        var refreshJwt = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: refreshClaims,
            expires: session.Expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );

        var handler = new JwtSecurityTokenHandler();

        return new TokenResponse
        {
            AccessToken = handler.WriteToken(accessJwt),
            RefreshToken = handler.WriteToken(refreshJwt),
            AccessTokenExpires = accessTokenExpires,
            RefreshTokenExpires = session.Expires
        };
    }

    private ClaimsPrincipal? GetPrincipalFromToken(string token)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        tokenHandler.InboundClaimTypeMap.Clear();

        var validationParams = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = false,
            ValidateIssuerSigningKey = true,
            ValidIssuer = _settings.Issuer,
            ValidAudience = _settings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SigningKey!)),
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = "role"
        };

        try
        {
            return tokenHandler.ValidateToken(token, validationParams, out _);
        }
        catch
        {
            return null;
        }
    }
}