using Microsoft.AspNetCore.HttpOverrides;

namespace LMS.API.Configs;

public static class InfrastructureConfig
{
    public static IServiceCollection SetupForwardedHeaders(this IServiceCollection services)
    {
        // Azure App Service / reverse proxy: surface the real client scheme via X-Forwarded-Proto
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        return services;
    }
}
