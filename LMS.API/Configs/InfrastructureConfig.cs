using Microsoft.AspNetCore.HttpOverrides;
using System.Net;

namespace LMS.API.Configs;

public static class InfrastructureConfig
{
    /// <remarks>
    /// X-Forwarded-* headers are only honoured from the proxies listed in ApiSettings:KnownProxies
    /// (IP addresses) and ApiSettings:KnownNetworks (CIDR ranges). Loopback is always trusted.
    /// </remarks>
    public static IServiceCollection SetupForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
    {
        var proxies = configuration.GetSection("ApiSettings:KnownProxies").Get<string[]>() ?? [];
        var networks = configuration.GetSection("ApiSettings:KnownNetworks").Get<string[]>() ?? [];

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;

            foreach (var proxy in proxies.Where(value => !string.IsNullOrWhiteSpace(value)))
                options.KnownProxies.Add(IPAddress.Parse(proxy));

            foreach (var network in networks.Where(value => !string.IsNullOrWhiteSpace(value)))
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        });

        return services;
    }
}
