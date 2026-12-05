using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;

namespace LMS.API.Configs;

public static class DatabaseConfig
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var appSettings = configuration.GetSection(nameof(ApiSettings)).Get<ApiSettings>();

        if (string.IsNullOrWhiteSpace(appSettings?.PostgresConnectionString))
            throw new MissingSettingException(nameof(ApiSettings.PostgresConnectionString));

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                appSettings.PostgresConnectionString,
                builder =>
                {
                    builder.MapEnum<Roles>();
                    builder.MapEnum<NewsTypes>();
                }
            )
        );

        return services;
    }
}
