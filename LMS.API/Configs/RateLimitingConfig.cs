using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace LMS.API.Configs;

public static class RateLimitingConfig
{
    public static IServiceCollection AddRateLimitingServices(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 100,
                    Window = TimeSpan.FromMinutes(1),
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0
                });
            });

            // // Stricter per-IP limiter for the login endpoint.
            // options.AddPolicy("login", context =>
            // {
            //     var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            //     return RateLimitPartition.GetFixedWindowLimiter($"login:{ip}", _ => new FixedWindowRateLimiterOptions
            //     {
            //         PermitLimit = 10,
            //         Window = TimeSpan.FromMinutes(1),
            //         QueueLimit = 0
            //     });
            // });

            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.Response.WriteAsync("Too many requests.", token);
            };
        });

        return services;
    }
}
