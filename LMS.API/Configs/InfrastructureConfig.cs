using Microsoft.AspNetCore.HttpOverrides;

namespace LMS.API.Configs;

public static class InfrastructureConfig
{
    public static IServiceCollection SetupForwardedHeaders(this IServiceCollection services)
    {

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        return services;
    }
}
