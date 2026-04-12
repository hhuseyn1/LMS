using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models.Requests;
using LMS.Domain.Models.Responses;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace LMS.Infrastructure.Services;

public class AuthenticationService(
    ApplicationDbContext context,
    IOptions<AuthenticationSettings> authOptions,
    IStudentService studentService) : IAuthenticationService
{
    private readonly ApplicationDbContext _context = context;
    private readonly AuthenticationSettings _settings = authOptions.Value;
    private readonly IStudentService _studentService = studentService;

    public async Task<TokenResponse> LoginAsync(LoginRequest request)
    {

        if (string.IsNullOrWhiteSpace(request.Email))
            throw new ParameterValidationException(nameof(request.Email));

        if (string.IsNullOrWhiteSpace(request.Password))
            throw new ParameterValidationException(nameof(request.Password));

        var user = await _context.AllUsers
            .FirstOrDefaultAsync(user => user.Email == request.Email);

        if (user is null || user.Disabled.HasValue)
            throw new UnauthorizedAccessException();

        var isPasswordValid = PasswordHasher.VerifyHashedPassword(user.Password, request.Password);
        if (!isPasswordValid)
            throw new UnauthorizedAccessException();

        return await CreateNewSessionAsync(user);
    }

    public async Task<TokenResponse> RegisterAdminAsync(RegisterAdminRequest request)
    {
        await ValidateRegisterRequestAsync(request);

        var hashedPassword = PasswordHasher.HashPassword(request.Password);
        var newAdmin = new Admin(request.Name, request.Surname, request.Email, hashedPassword);

        _context.Admins.Add(newAdmin);
        await _context.SaveChangesAsync();

        return await CreateNewSessionAsync(newAdmin);
    }

    public async Task<TokenResponse> RegisterManagerAsync(RegisterManagerRequest request)
    {
        await ValidateRegisterRequestAsync(request);

        var hashedPassword = PasswordHasher.HashPassword(request.Password);
        var newManager = new Manager(request.Name, request.Surname, request.Email, hashedPassword);

        _context.Managers.Add(newManager);
        await _context.SaveChangesAsync();

        return await CreateNewSessionAsync(newManager);
    }

    public async Task<TokenResponse> RegisterTeacherAsync(RegisterTeacherRequest request)
    {
        await ValidateRegisterRequestAsync(request);

        var hashedPassword = PasswordHasher.HashPassword(request.Password);
        var newTeacher = new Teacher(request.Name, request.Surname, request.Email, hashedPassword);

        _context.Teachers.Add(newTeacher);
        await _context.SaveChangesAsync();

        return await CreateNewSessionAsync(newTeacher);
    }

    public async Task<TokenResponse> RegisterStudentAsync(RegisterStudentRequest request)
    {
        await ValidateRegisterRequestAsync(request);

        Group group;
        if (request.GroupId == Guid.Empty)
        {
            var defaultGroupId = await _studentService.GetDefaultGroupIdForNewEnrollmentAsync();
            group = await _context.Groups.FirstOrDefaultAsync(dbGroup => dbGroup.Id == defaultGroupId)
                ?? throw new GroupNotFoundException(defaultGroupId);
        }
        else
        {
            group = await _context.Groups.FirstOrDefaultAsync(dbGroup => dbGroup.Id == request.GroupId)
                ?? throw new GroupNotFoundException(request.GroupId);
        }

        var hashedPassword = PasswordHasher.HashPassword(request.Password);
        var newStudent = new Student(request.Name, request.Surname, request.Email, hashedPassword)
        {
            GroupId = group.Id,
            Group = group
        };

        _context.Students.Add(newStudent);
        await _context.SaveChangesAsync();

        return await CreateNewSessionAsync(newStudent);
    }

    public async Task ResetPasswordAsync(Guid userId, ResetPasswordRequest request, Guid currentUserId)
    {
        if (userId == Guid.Empty)
            throw new ParameterValidationException(nameof(userId));

        if (string.IsNullOrWhiteSpace(request.NewPassword))
            throw new ParameterValidationException(nameof(request.NewPassword));

        if (request.NewPassword.Length < 6)
            throw new ParameterValidationException("Password must be at least 6 characters");

        var currentUser = await _context.AllUsers
            .FirstOrDefaultAsync(user => user.Id == currentUserId);

        if (currentUser is null)
            throw new UserNotFoundException(currentUserId);

        var targetUser = await _context.AllUsers
            .FirstOrDefaultAsync(user => user.Id == userId);

        if (targetUser is null)
            throw new UserNotFoundException(userId);

        ValidateResetPermission(currentUser, targetUser);

        targetUser.Password = PasswordHasher.HashPassword(request.NewPassword);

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
        if (string.IsNullOrWhiteSpace(request.AccessToken) ||
            string.IsNullOrWhiteSpace(request.RefreshToken))
            throw new ParameterValidationException("Invalid tokens");

        var accessPrincipal = GetPrincipalFromToken(request.AccessToken);
        var refreshPrincipal = GetPrincipalFromToken(request.RefreshToken);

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

        var user = await _context.AllUsers
            .FirstOrDefaultAsync(user => user.Id == session.UserId);

        if (user is null || user.Disabled.HasValue)
            throw new UnauthorizedAccessException();

        session.AccessTokenId = Guid.NewGuid();
        session.RefreshTokenId = Guid.NewGuid();
        session.Refreshed = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return CreateSessionTokens(user, session);
    }

    public async Task LogoutAsync(Guid sessionId)
    {
        var session = await _context.Sessions
            .FirstOrDefaultAsync(session => session.Id == sessionId);

        if (session is not null)
        {
            _context.Sessions.Remove(session);
            await _context.SaveChangesAsync();
        }
    }

    public async Task LogoutAllAsync(Guid userId)
    {
        await _context.Sessions.Where(session => session.UserId == userId).ExecuteDeleteAsync();
    }

    private async Task ValidateRegisterRequestAsync(RegisterRequestBase request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ParameterValidationException(nameof(request.Name));

        if (string.IsNullOrWhiteSpace(request.Surname))
            throw new ParameterValidationException(nameof(request.Surname));

        if (string.IsNullOrWhiteSpace(request.Email))
            throw new ParameterValidationException(nameof(request.Email));

        if (string.IsNullOrWhiteSpace(request.Password))
            throw new ParameterValidationException(nameof(request.Password));

        if (request.Password.Length < 6)
            throw new ParameterValidationException("Password must be at least 6 characters");

        var emailExists = await _context.AllUsers.AnyAsync(user => user.Email == request.Email);

        if (emailExists)
            throw new UserAlreadyExistsException(request.Email);
    }

    private Task<User?> FindUserByIdForUpdateAsync(Guid userId)
    {
        return _context.AllUsers.FirstOrDefaultAsync(user => user.Id == userId);
    }

    private async Task<TokenResponse> CreateNewSessionAsync(User user)
    {
        var session = new Session
        {
            UserId = user.Id,
            AccessTokenId = Guid.NewGuid(),
            RefreshTokenId = Guid.NewGuid(),
            Expires = DateTime.UtcNow.AddDays(30)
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
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("name", $"{user.Name} {user.Surname}")
        };

        var refreshClaims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Sid, session.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, session.RefreshTokenId.ToString()),
        };

        var accessJwt = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: accessClaims,
            expires: DateTime.UtcNow.AddMinutes(30),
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
            AccessTokenExpires = accessJwt.ValidTo,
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