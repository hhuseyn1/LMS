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

        // SignalR backplane: Redis in prod so hub groups span instances; in-process for dev.
        if (!string.IsNullOrEmpty(redisConnection))
        {
            services.AddSignalR()
                .AddStackExchangeRedis(redisConnection, options =>
                {
                    options.Configuration.ChannelPrefix = RedisChannel.Literal("LMS");
                });
        }
        else
        {
            services.AddSignalR();
            if (!environment.IsDevelopment())
                throw new InvalidOperationException(
                    "Redis connection string is required in non-Development environments.");
        }

        return services;
    }
}
