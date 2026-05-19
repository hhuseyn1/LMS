using Azure.Identity;
using Elastic.Ingest.Elasticsearch.DataStreams;
using Elastic.Serilog.Sinks;
using FluentValidation;
using FluentValidation.AspNetCore;
using LMS.API.Configs;
using LMS.API.Middlewares;
using LMS.API.Services;
using LMS.Application.Interfaces;
using LMS.Application.Services;
using LMS.Application.Constants;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.API.Hubs;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Services;
using LMS.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Serialization;
using Serilog;

var builder = WebApplication.CreateBuilder(args);


if (builder.Environment.IsProduction())
{
    var keyVaultUrl = builder.Configuration["KeyVaultConfig:KeyVaultUrl"];
    if (!string.IsNullOrEmpty(keyVaultUrl))
    {
        var credential = new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned);

        builder.Configuration.AddAzureKeyVault(new Uri(keyVaultUrl), credential);
    }
}

var authSection = builder.Configuration.GetSection(nameof(AuthenticationSettings));
builder.Services.Configure<AuthenticationSettings>(authSection);
var authSettings = authSection.Get<AuthenticationSettings>();

var appSection = builder.Configuration.GetSection(nameof(ApiSettings));
builder.Services.Configure<ApiSettings>(appSection);
var appSettings = appSection.Get<ApiSettings>();

var aiSection = builder.Configuration.GetSection(nameof(OpenAISettings));
builder.Services.Configure<OpenAISettings>(aiSection);
var aiSettings = aiSection.Get<OpenAISettings>();

builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection(nameof(EmailSettings)));
builder.Services.Configure<StripeSettings>(builder.Configuration.GetSection(nameof(StripeSettings)));

if (string.IsNullOrWhiteSpace(appSettings?.ElasticsearchBaseAddress))
    throw new MissingSettingException(nameof(appSettings.ElasticsearchBaseAddress));

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.Elasticsearch([new Uri(appSettings.ElasticsearchBaseAddress)],
        options => options.DataStream = new DataStreamName("logs", builder.Environment.ApplicationName,
            builder.Environment.EnvironmentName))
    .CreateLogger();

builder.Services.AddSerilog();

if (string.IsNullOrWhiteSpace(appSettings?.PostgresConnectionString))
    throw new MissingSettingException(nameof(ApiSettings.PostgresConnectionString));

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        appSettings.PostgresConnectionString,
        builder =>
        {
            builder.MapEnum<Roles>();
            builder.MapEnum<NewsTypes>();
        }
    )
);

builder.Services.AddMemoryCache();
builder.Services.AddScoped<IFileStorageService, LocalDiskFileStorageService>();
builder.Services.AddInfrastructureServices();
builder.Services.AddValidatorsFromAssembly(typeof(AppConstants).Assembly);
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddControllers()
    .SetupCustomModelValidationResponse()
    .AddNewtonsoftJson(options => options.SerializerSettings.ContractResolver = new DefaultContractResolver());

builder.Services.AddHostedService<PaymentReminderBackgroundService>();
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddTransient<GlobalExceptionHandlingMiddleware>();
builder.Services.SetupAuth(authSettings);

if (builder.Environment.IsDevelopment())
    builder.Services.SetupSwagger(builder.Environment.ApplicationName);

builder.Services.SetupCorsPolicy(builder.Configuration, builder.Environment.IsDevelopment());

var app = builder.Build();

app.EnableCorsPolicy();
app.UseMiddleware<GlobalExceptionHandlingMiddleware>();
app.EnableAuth();
app.UseStaticFiles();

using var scope = app.Services.CreateScope();
var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
var passwordService = scope.ServiceProvider.GetRequiredService<IPasswordService>();

await context.Database.MigrateAsync();

if (app.Environment.IsDevelopment())
    app.EnableSwagger();

await DbSeeder.SeedAsync(context, passwordService);

app.MapControllers();
app.MapHub<SupportHub>("/hubs/support");
app.Run();