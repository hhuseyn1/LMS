using LMS.Application.Constants;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Settings;
using LMS.Domain.Exceptions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

namespace LMS.API.Configs;

public static class AuthConfig
{
    private static readonly HashSet<string> CompromisedSigningKeys = [""];

    public static AuthenticationBuilder SetupAuth(this IServiceCollection services, AuthenticationSettings? settings)
    {
        if (string.IsNullOrWhiteSpace(settings?.Issuer))
            throw new MissingSettingException(nameof(AuthenticationSettings.Issuer));

        if (string.IsNullOrWhiteSpace(settings?.Audience))
            throw new MissingSettingException(nameof(AuthenticationSettings.Audience));

        if (string.IsNullOrWhiteSpace(settings?.SigningKey))
            throw new MissingSettingException(nameof(AuthenticationSettings.SigningKey));

        if (settings.SigningKey.Length < 32)
            throw new InvalidOperationException("AuthenticationSettings:SigningKey must be at least 32 characters long.");

        if (CompromisedSigningKeys.Contains(settings.SigningKey))
            throw new InvalidOperationException("AuthenticationSettings:SigningKey is a key that was committed to source control. Generate a new one.");

        return services
         .AddAuthentication(options =>
         {
             options.DefaultAuthenticateScheme = "AuthScheme";
             options.DefaultChallengeScheme = "AuthScheme";
         })
         .AddJwtBearer("AuthScheme", options =>
         {
             options.MapInboundClaims = false;
             options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
             {
                 OnMessageReceived = context =>
                 {
                     var token = context.Request.Query["access_token"];
                     if (!string.IsNullOrEmpty(token) && context.Request.Path.StartsWithSegments("/hubs"))
                         context.Token = token;
                     return Task.CompletedTask;
                 },
                 OnTokenValidated = async context =>
                 {
                     var tokenUse = context.Principal?.FindFirst("token_use")?.Value;
                     var hasRole = context.Principal?.FindFirst("role") is not null;

                     if (tokenUse == "refresh" || (tokenUse is null && !hasRole))
                     {
                         context.Fail("Refresh tokens cannot be used to access the API");
                         return;
                     }

                     var sidValue = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sid)?.Value;

                     if (string.IsNullOrEmpty(sidValue) || !Guid.TryParse(sidValue, out var sessionId))
                     {
                         context.Fail("Token is not bound to a session");
                         return;
                     }

                     var services = context.HttpContext.RequestServices;
                     var cache = services.GetRequiredService<IDistributedCache>();
                     var cacheKey = AppConstants.SessionCacheKey(sessionId);

                     var cached = await cache.GetStringAsync(cacheKey);
                     bool sessionExists;
                     if (cached is null)
                     {
                         var db = services.GetRequiredService<ApplicationDbContext>();
                         sessionExists = await db.Sessions.AsNoTracking().AnyAsync(s => s.Id == sessionId);
                         await cache.SetStringAsync(cacheKey, sessionExists ? "1" : "0",
                             new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = AppConstants.SessionCacheTtl });
                     }
                     else
                     {
                         sessionExists = cached == "1";
                     }

                     if (!sessionExists)
                         context.Fail("Session revoked");
                 }
             };
             options.TokenValidationParameters = new TokenValidationParameters
             {
                 ValidateIssuer = true,
                 ValidateAudience = true,
                 ValidateLifetime = true,
                 ClockSkew = TimeSpan.Zero,
                 ValidateIssuerSigningKey = true,
                 ValidIssuer = settings.Issuer,
                 ValidAudience = settings.Audience,
                 IssuerSigningKey = new SymmetricSecurityKey(
                     Encoding.UTF8.GetBytes(settings.SigningKey)
                 ),
                 NameClaimType = JwtRegisteredClaimNames.Sub,
                 RoleClaimType = "role"
             };
         });
    }

    public static IApplicationBuilder EnableAuth(this IApplicationBuilder app)
    {
        app.UseAuthentication();
        app.UseAuthorization();

        return app;
    }
}