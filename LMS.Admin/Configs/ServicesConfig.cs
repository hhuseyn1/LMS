using LMS.Admin.Services;
using LMS.Admin.Settings;
using LMS.Domain.Exceptions;
using LMS.Domain.Interfaces;
using LMS.Client.ApiClients;
using Microsoft.AspNetCore.Components.Authorization;

namespace LMS.Admin.Configs;

public static class ServicesConfig
{
    public static IServiceCollection AddApiClients(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration
            .GetSection(nameof(ApplicationSettings))
            .Get<ApplicationSettings>()
            ?? throw new MissingSettingException(nameof(ApplicationSettings));

        if (string.IsNullOrWhiteSpace(settings.ApiBaseAddress))
            throw new MissingSettingException(nameof(ApplicationSettings.ApiBaseAddress));

        var baseUri = new Uri(settings.ApiBaseAddress);

        services.AddHttpClient("AuthRefresh", client => client.BaseAddress = baseUri);

        services
            .AddHttpClient<AuthenticationApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>();

        services
            .AddHttpClient<UserApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<NewsApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<StudentApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<TeacherApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<ManagerApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<GroupApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<ExamApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<HomeworkApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<AdminApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<LessonApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<AttendanceApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<GroupScheduleRulesApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<RoomApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<SupportApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<FacultyApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<CourseApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<TrackApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<StudentTrackApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<PaymentApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<PaymentPlanTypeApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<CouponApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<AcademicLeaveApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<StudentCommentApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        services
            .AddHttpClient<TeacherReviewApiClient>(client => client.BaseAddress = baseUri)
            .AddHttpMessageHandler<ApiErrorHandlingHandler>()
            .AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

        return services;
    }

    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddSingleton<ToastService>();
        services.AddScoped<LocalStorage>();
        services.AddSingleton<PhotoUrlHelper>();

        services.AddTransient<ApiErrorHandlingHandler>();
        services.AddScoped<CustomAuthorizationMessageHandler>();

        services.AddScoped<TokenProvider>();
        services.AddScoped<ITokenProvider>(sp =>
            sp.GetRequiredService<TokenProvider>());
        services.AddScoped<CustomAuthenticationStateProvider>();
        services.AddScoped<AuthenticationStateProvider>(sp =>
            sp.GetRequiredService<CustomAuthenticationStateProvider>());

        services.AddScoped<ManagerTableDataSource>();
        services.AddScoped<GroupTableDataSource>();
        services.AddScoped<NewsTableDataSource>();
        services.AddScoped<StudentTableDataSource>();
        services.AddScoped<TeacherTableDataSource>();

        return services;
    }
}