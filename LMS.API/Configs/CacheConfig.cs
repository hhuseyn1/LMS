namespace LMS.API.Configs;

public static class CacheConfig
{
    public static IServiceCollection AddCacheServices(this IServiceCollection services, IConfiguration configuration)
    {
        var redisConnection = configuration.GetValue<string>("RedisSettings:ConnectionString");

        // Distributed cache: Redis in prod (shared login lockout + session-revocation cache),
        // in-memory fallback for single-instance dev.
        if (!string.IsNullOrEmpty(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "LMS:";
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        return services;
    }
}
