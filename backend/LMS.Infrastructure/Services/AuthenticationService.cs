using LMS.Application.Constants;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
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
    IAttemptTracker attemptTracker,
    IDistributedCache cache) : IAuthenticationService
{
    private readonly ApplicationDbContext _context = context;
    private readonly AuthenticationSettings _settings = authOptions.Value;
    private readonly IPasswordService _passwordService = passwordService;
    private readonly IAttemptTracker _attemptTracker = attemptTracker;
    private readonly IDistributedCache _cache = cache;

    private const int MaxAttemptsPerAccountAndIp = 5;
    private const int MaxFailuresPerIp = 40;
    private const int MaxAttemptsPerAccount = 30;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan AccountWindow = TimeSpan.FromHours(1);

    private const string TokenUseClaim = "token_use";
    private const string AccessTokenUse = "access";
    private const string RefreshTokenUse = "refresh";

    private static readonly Lazy<string> DummyPasswordHash = new(() => new PasswordHasher().HashPassword(Guid.NewGuid().ToString("N")));

    public async Task<TokenResponse> LoginAsync(LoginRequest request, string? clientIp = null)
    {
        var email = request.Email!.Trim();
        var normalizedEmail = UserEmailExtensions.NormalizeEmail(email);
        var ip = string.IsNullOrWhiteSpace(clientIp) ? "unknown" : clientIp;

        var accountKey = $"login:{normalizedEmail}|{ip}";
        var accountTotalKey = $"login-account:{normalizedEmail}";
        var ipKey = $"login-ip:{ip}";

        // Count the attempt before checking the password so concurrent guesses cannot slip past the limit.
        // The account comes first, so retries on one locked account do not use up the limit of everyone behind
        // the same address.
        if (await _attemptTracker.AddAsync(accountKey, 1, LockoutDuration) > MaxAttemptsPerAccountAndIp)
            throw new TooManyRequestsException();

        if (await _attemptTracker.AddAsync(ipKey, 1, LockoutDuration) > MaxFailuresPerIp)
            throw new TooManyRequestsException();

        // Guesses spread over many addresses. Counted only for attempts that passed the limits above,
        // so a single address cannot lock somebody else's account.
        if (await _attemptTracker.AddAsync(accountTotalKey, 1, AccountWindow) > MaxAttemptsPerAccount)
            throw new TooManyRequestsException();

        // Older accounts may be stored in mixed case; an exact match wins if two differ only by case.
        var user = await _context.Users
            .Where(user => user.Email.ToLower() == normalizedEmail)
            .OrderByDescending(user => user.Email == email)
            .FirstOrDefaultAsync();

        // Verify against a dummy hash for unknown/disabled users so response time does not reveal which emails exist.
        var passwordHash = user is null || user.Disabled.HasValue ? DummyPasswordHash.Value : user.Password;
        var isPasswordValid = _passwordService.VerifyPassword(passwordHash, request.Password!);

        if (user is null || user.Disabled.HasValue || !isPasswordValid)
            throw new UnauthorizedAccessException();

        await _attemptTracker.ResetAsync(accountKey);
        await _attemptTracker.ResetAsync(accountTotalKey);
        await _attemptTracker.AddAsync(ipKey, -1, LockoutDuration);

        if (user is Student { IsFrozen: true })
            throw new AccountFrozenException();

        if (_passwordService.NeedsRehash(user.Password))
        {
            user.Password = _passwordService.HashPassword(request.Password!);
            await _context.SaveChangesAsync();
        }

        return await CreateNewSessionAsync(user);
    }

    public async Task RegisterAdminAsync(RegisterAdminRequest request)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireEmailLockAsync(request.Email);

        await ValidateRegisterRequestAsync(request);

        var hashedPassword = _passwordService.HashPassword(request.Password);
        var newAdmin = new Admin(request.Name, request.Surname, UserEmailExtensions.NormalizeEmail(request.Email), hashedPassword);

        _context.Admins.Add(newAdmin);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task ResetPasswordAsync(Guid userId, ResetPasswordRequest request, Guid currentUserId)
    {
        if (userId == Guid.Empty)
            throw new ParameterValidationException(nameof(userId));

        // Changing your own password must prove the current one, so it goes through ChangePasswordAsync.
        if (userId == currentUserId)
            throw new ParameterValidationException(nameof(userId), "Use the change password form for your own account.");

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

        if (!IsTokenUse(accessPrincipal, AccessTokenUse) || !IsTokenUse(refreshPrincipal, RefreshTokenUse))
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

        var refreshJti = refreshPrincipal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        if (!Guid.TryParse(refreshJti, out var refreshTokenId))
            throw new UnauthorizedAccessException();

        var now = DateTime.UtcNow;

        var session = await _context.Sessions
            .AsNoTracking()
            .Include(session => session.User)
            .FirstOrDefaultAsync(session => session.Id == sessionId);

        if (session is null || session.Expires < now)
            throw new UnauthorizedAccessException();

        // A session cannot be extended forever by refreshing.
        if (session.Created.AddDays(AppConstants.SessionMaxAgeDays) < now)
        {
            await RevokeSessionAsync(sessionId);
            throw new UnauthorizedAccessException();
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(user => user.Id == session.UserId);

        if (user is null || user.Disabled.HasValue)
            throw new UnauthorizedAccessException();

        if (user is Student { IsFrozen: true })
            throw new AccountFrozenException();

        if (refreshTokenId == session.RefreshTokenId)
        {
            var newExpires = Min(now.AddDays(_settings.RefreshTokenExpiresInDays), session.Created.AddDays(AppConstants.SessionMaxAgeDays));

            // Conditional on the presented token still being current, so two parallel refreshes cannot both rotate it.
            var rotated = await _context.Sessions
                .Where(candidate => candidate.Id == sessionId && candidate.RefreshTokenId == refreshTokenId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(candidate => candidate.AccessTokenId, Guid.NewGuid())
                    .SetProperty(candidate => candidate.PreviousRefreshTokenId, refreshTokenId)
                    .SetProperty(candidate => candidate.RefreshTokenId, Guid.NewGuid())
                    .SetProperty(candidate => candidate.Refreshed, now)
                    .SetProperty(candidate => candidate.Expires, newExpires));

            if (rotated == 0)
                return await RefreshAfterConcurrentRotationAsync(user, sessionId, refreshTokenId, now);
        }
        else
        {
            return await RefreshAfterConcurrentRotationAsync(user, sessionId, refreshTokenId, now);
        }

        var current = await _context.Sessions.AsNoTracking().FirstAsync(candidate => candidate.Id == sessionId);

        return CreateSessionTokens(user, current);
    }

    /// <remarks>
    /// The presented refresh token is not the current one. If it was the previous one and was rotated moments ago,
    /// this is a parallel refresh (for example two browser tabs) and gets the current tokens. Otherwise an old token
    /// is being replayed, so the whole session is revoked.
    /// </remarks>
    private async Task<TokenResponse> RefreshAfterConcurrentRotationAsync(User user, Guid sessionId, Guid presentedTokenId, DateTime now)
    {
        var session = await _context.Sessions.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == sessionId)
            ?? throw new UnauthorizedAccessException();

        var isRecentPrevious = session.PreviousRefreshTokenId == presentedTokenId
            && session.Refreshed.HasValue
            && now - session.Refreshed.Value <= AppConstants.RefreshReuseGrace;

        if (!isRecentPrevious)
        {
            await RevokeSessionAsync(sessionId);
            throw new UnauthorizedAccessException();
        }

        return CreateSessionTokens(user, session);
    }

    private async Task RevokeSessionAsync(Guid sessionId)
    {
        await _context.Sessions.Where(session => session.Id == sessionId).ExecuteDeleteAsync();
        await _cache.RemoveAsync(AppConstants.SessionCacheKey(sessionId));
    }

    private static DateTime Min(DateTime first, DateTime second) => first < second ? first : second;

    public async Task ChangePasswordAsync(Guid userId, Guid currentSessionId, ChangePasswordRequest request)
    {
        var attemptsKey = $"password-change:{userId}";
        if (await _attemptTracker.AddAsync(attemptsKey, 1, LockoutDuration) > MaxAttemptsPerAccountAndIp)
            throw new TooManyRequestsException();

        var user = await _context.Users.FirstOrDefaultAsync(user => user.Id == userId)
            ?? throw new UserNotFoundException(userId);

        if (!_passwordService.VerifyPassword(user.Password, request.CurrentPassword!))
            throw new ParameterValidationException("CurrentPassword", "The current password is incorrect.");

        user.Password = _passwordService.HashPassword(request.NewPassword!);
        await _context.SaveChangesAsync();
        await _attemptTracker.ResetAsync(attemptsKey);

        // Sign out everywhere else; this session stays signed in.
        var otherSessionIds = await _context.Sessions
            .Where(session => session.UserId == userId && session.Id != currentSessionId)
            .Select(session => session.Id)
            .ToListAsync();

        await _context.Sessions.Where(session => session.UserId == userId && session.Id != currentSessionId).ExecuteDeleteAsync();

        foreach (var id in otherSessionIds)
            await _cache.RemoveAsync(AppConstants.SessionCacheKey(id));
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

    private async Task ValidateRegisterRequestAsync(RegisterRequestBase request)
    {
        var emailExists = await _context.WithEmail(request.Email).AnyAsync();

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
            new Claim(TokenUseClaim, AccessTokenUse),
        };

        var refreshClaims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Sid, session.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, session.RefreshTokenId.ToString()),
            new Claim(TokenUseClaim, RefreshTokenUse),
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

    private static bool IsTokenUse(ClaimsPrincipal principal, string expected)
    {
        var use = principal.FindFirst(TokenUseClaim)?.Value;

        if (use is not null)
            return use == expected;

        // Tokens issued before the claim existed: only access tokens carry a role.
        var hasRole = principal.FindFirst("role") is not null;
        return expected == AccessTokenUse ? hasRole : !hasRole;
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