using LMS.API.Hubs;
using Microsoft.AspNetCore.SignalR;
using StackExchange.Redis;

namespace LMS.API.Configs;

public static class SignalRConfig
{
    public static IServiceCollection AddSignalRServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var redisConnection = configuration.GetValue<string>("RedisSettings:ConnectionString");

        if (!string.IsNullOrEmpty(redisConnection))
        {
            services.AddSignalR(options => options.AddFilter<SessionHubFilter>())
                .AddStackExchangeRedis(redisConnection, options =>
                {
                    options.Configuration.ChannelPrefix = RedisChannel.Literal("LMS");
                });
        }
        else
        {
            services.AddSignalR(options => options.AddFilter<SessionHubFilter>());
            if (!environment.IsDevelopment())
                throw new InvalidOperationException(
                    "Redis connection string is required in non-Development environments.");
        }

        return services;
    }
}
