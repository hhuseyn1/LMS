namespace LMS.API.Configs;

public static class CorsConfig
{
    public static IServiceCollection SetupCorsPolicy(this IServiceCollection services)
    {
        services.AddCors(options =>
                options.AddPolicy(
                    name: "Public",
                    builder => builder.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

        return services;
    }

    public static IApplicationBuilder EnableCorsPolicy(this IApplicationBuilder app)
    {
        app.UseCors("Public");
        return app;
    }
}   