using Microsoft.AspNetCore.RateLimiting;
using System.IdentityModel.Tokens.Jwt;
using System.Threading.RateLimiting;

namespace LMS.API.Configs;

public static class RateLimitPolicies
{
    public const string Login = "login";
    public const string Refresh = "refresh";
    public const string Expensive = "expensive";
    public const string Uploads = "uploads";
    public const string Support = "support";
}

public static class RateLimitingConfig
{
    public static IServiceCollection AddRateLimitingServices(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                Window($"global:{PartitionKey(context)}", context.User.Identity?.IsAuthenticated == true ? 600 : 120, TimeSpan.FromMinutes(1)));

            options.AddPolicy(RateLimitPolicies.Login, context =>
                Window($"login:{Ip(context)}", 20, TimeSpan.FromMinutes(1)));

            options.AddPolicy(RateLimitPolicies.Refresh, context =>
                Window($"refresh:{Ip(context)}", 30, TimeSpan.FromMinutes(1)));

            options.AddPolicy(RateLimitPolicies.Expensive, context =>
                Window($"expensive:{PartitionKey(context)}", 30, TimeSpan.FromMinutes(1)));

            options.AddPolicy(RateLimitPolicies.Uploads, context =>
                Window($"uploads:{PartitionKey(context)}", 20, TimeSpan.FromMinutes(1)));

            options.AddPolicy(RateLimitPolicies.Support, context =>
                Window($"support:{PartitionKey(context)}", 10, TimeSpan.FromMinutes(1)));

            options.OnRejected = async (context, token) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();

                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.Response.WriteAsJsonAsync(new { Message = "Too many requests. Please slow down and try again shortly." }, token);
            };
        });

        return services;
    }

    private static RateLimitPartition<string> Window(string key, int limit, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit,
            Window = window,
            QueueLimit = 0,
            AutoReplenishment = true
        });

    private static string Ip(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static string PartitionKey(HttpContext context)
    {
        var userId = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return string.IsNullOrEmpty(userId) ? Ip(context) : userId;
    }
}
