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
        var proxies = Values(configuration, "ApiSettings:KnownProxies");
        var networks = Values(configuration, "ApiSettings:KnownNetworks");

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;

            foreach (var proxy in proxies)
                options.KnownProxies.Add(IPAddress.Parse(proxy));

            foreach (var network in networks)
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        });

        return services;
    }

    public static bool HasKnownProxies(IConfiguration configuration) =>
        Values(configuration, "ApiSettings:KnownProxies").Length > 0
        || Values(configuration, "ApiSettings:KnownNetworks").Length > 0;

    public static WebApplication WarnAboutMissingProxies(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() && !HasKnownProxies(app.Configuration))
            app.Logger.LogWarning(
                "ApiSettings:KnownProxies and ApiSettings:KnownNetworks are empty. Behind a proxy, all clients share one address, so they share the same rate and login limits.");

        return app;
    }

    // An entry left empty in the environment file still arrives as an empty string.
    private static string[] Values(IConfiguration configuration, string key) =>
        (configuration.GetSection(key).Get<string[]>() ?? [])
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToArray();
}
