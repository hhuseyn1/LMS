using LMS.API.Services;
using LMS.Application.Interfaces;
using StackExchange.Redis;

namespace LMS.API.Configs;

public static class CacheConfig
{
    public static IServiceCollection AddCacheServices(this IServiceCollection services, IConfiguration configuration)
    {
        var redisConnection = configuration.GetValue<string>("RedisSettings:ConnectionString");

        if (!string.IsNullOrEmpty(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "LMS:";
            });

            services.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                var options = ConfigurationOptions.Parse(redisConnection);
                options.AbortOnConnectFail = false;
                return ConnectionMultiplexer.Connect(options);
            });
            services.AddSingleton<IAttemptTracker, RedisAttemptTracker>();
        }
        else
        {
            services.AddDistributedMemoryCache();
            services.AddSingleton<IAttemptTracker, InMemoryAttemptTracker>();
        }

        return services;
    }
}
