namespace LMS.API.Configs;

public static class SecurityHeadersConfig
{
    public static WebApplication UseSecurityHeaders(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["X-Frame-Options"] = "DENY";
            context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

            var isSwaggerRequest = app.Environment.IsDevelopment() &&
                context.Request.Path.StartsWithSegments("/swagger");

            context.Response.Headers["Content-Security-Policy"] = isSwaggerRequest
                ? "default-src 'self'; script-src 'self' 'unsafe-inline'; " +
                  "style-src 'self' 'unsafe-inline'; img-src 'self' data:;"
                : "default-src 'none'; img-src 'self'; style-src 'self'; " +
                  "script-src 'none'; frame-ancestors 'none';";
            await next();
        });

        return app;
    }

    public static WebApplication UseUploadsProtection(this WebApplication app)
    {

        app.Use(async (context, next) =>
        {
            var path = new PathString("/" + string.Join('/',
                Uri.UnescapeDataString(context.Request.Path.Value ?? string.Empty)
                    .Replace('\\', '/')
                    .Split('/', StringSplitOptions.RemoveEmptyEntries)));

            if (path.StartsWithSegments("/uploads/homeworks") ||
                path.StartsWithSegments("/uploads/submissions") ||
                path.StartsWithSegments("/uploads/exam-guides") ||
                path.StartsWithSegments("/uploads/exam-submissions"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            await next();
        });

        return app;
    }
}
