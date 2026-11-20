using FluentValidation;
using FluentValidation.AspNetCore;
using LMS.API.Configs;
using LMS.API.Hubs;
using LMS.API.Middlewares;
using LMS.API.Services;
using LMS.Application.Constants;
using LMS.Application.Interfaces;
using LMS.Application.Services;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Services;
using LMS.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Serialization;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.AddKeyVault();

builder.Services.Configure<AuthenticationSettings>(builder.Configuration.GetSection(nameof(AuthenticationSettings)));
builder.Services.Configure<ApiSettings>(builder.Configuration.GetSection(nameof(ApiSettings)));
builder.Services.Configure<OpenAISettings>(builder.Configuration.GetSection(nameof(OpenAISettings)));
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection(nameof(EmailSettings)));
builder.Services.Configure<StripeSettings>(builder.Configuration.GetSection(nameof(StripeSettings)));
builder.Services.Configure<BlobStorageSettings>(builder.Configuration.GetSection(nameof(BlobStorageSettings)));

var authSettings = builder.Configuration.GetSection(nameof(AuthenticationSettings)).Get<AuthenticationSettings>();

builder.AddSerilogLogging();

builder.WebHost.ConfigureKestrel(options =>
    options.Limits.MaxRequestBodySize = 25 * 1024 * 1024);

builder.Services.AddControllers(options => options.Filters.Add<LMS.API.Filters.PaginationParametersFilter>())
    .SetupCustomModelValidationResponse()
    .AddNewtonsoftJson(options => options.SerializerSettings.ContractResolver = new DefaultContractResolver());
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddMemoryCache();

if (builder.Environment.IsDevelopment())
    builder.Services.AddScoped<IFileStorageService, LocalDiskFileStorageService>();
else if (!string.IsNullOrWhiteSpace(builder.Configuration["BlobStorageSettings:ConnectionString"]))
    builder.Services.AddScoped<IFileStorageService, AzureBlobFileStorageService>();
else
    throw new InvalidOperationException(
        "BlobStorageSettings:ConnectionString is required outside the Development environment.");

builder.Services.AddInfrastructureServices();
builder.Services.AddValidatorsFromAssembly(typeof(AppConstants).Assembly);
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddHostedService<PaymentReminderBackgroundService>();
builder.Services.AddTransient<GlobalExceptionHandlingMiddleware>();

builder.Services.SetupForwardedHeaders(builder.Configuration);
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddCacheServices(builder.Configuration);
builder.Services.AddSignalRServices(builder.Configuration, builder.Environment);

builder.Services.SetupAuth(authSettings);
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddRateLimitingServices();
builder.Services.SetupCorsPolicy(builder.Configuration, builder.Environment.IsDevelopment());

if (builder.Environment.IsDevelopment())
    builder.Services.SetupSwagger(builder.Environment.ApplicationName);

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
    app.UseHsts();
}

app.UseSecurityHeaders();

// Logs method and path only: query strings can carry SignalR access tokens.
app.UseSerilogRequestLogging(options =>
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms");

app.UseUploadsProtection();
app.UseStaticFiles();
app.EnableCorsPolicy();
app.UseMiddleware<GlobalExceptionHandlingMiddleware>();
if (app.Environment.IsDevelopment())
    app.EnableSwagger();
app.EnableAuth();
app.UseRateLimiter();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var passwordService = scope.ServiceProvider.GetRequiredService<IPasswordService>();

    await context.Database.MigrateAsync();

    if (app.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("ApiSettings:SeedDemoData"))
    {
        await DbSeeder.SeedAsync(context, passwordService);
        await DemoDataSeeder.SeedAsync(context, passwordService);
    }
}

app.MapControllers();
app.MapHub<SupportHub>("/hubs/support");
app.MapHub<QuizHub>("/hubs/quiz");

app.Run();