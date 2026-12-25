using LMS.Application.Interfaces;
using LMS.Infrastructure.Services;

namespace LMS.API.Configs;

public static class ServicesConfig
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddScoped<IAccessService, AccessService>();
        services.AddScoped<IStudentService, StudentService>();
        services.AddScoped<ITeacherService, TeacherService>();
        services.AddScoped<IManagerService, ManagerService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IPasswordService, PasswordHasher>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ISessionValidator, SessionValidator>();
        services.AddScoped<IGroupService, GroupService>();
        services.AddScoped<IHomeworkService, HomeworkService>();
        services.AddScoped<ILessonService, LessonService>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<INewsService, NewsService>();
        services.AddScoped<IFacultyService, FacultyService>();
        services.AddScoped<ICourseService, CourseService>();
        services.AddScoped<ITrackService, TrackService>();
        services.AddScoped<ITrackEnrollmentService, TrackEnrollmentService>();
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<IGroupScheduleService, GroupScheduleService>();
        services.AddScoped<IExamService, ExamService>();
        services.AddScoped<IQuizService, QuizService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IPaymentPlanTypeService, PaymentPlanTypeService>();
        services.AddScoped<IAcademicLeaveService, AcademicLeaveService>();
        services.AddScoped<IStudentCommentService, StudentCommentService>();
        services.AddScoped<ITeacherReviewService, TeacherReviewService>();
        services.AddScoped<ITranscriptPdfService, TranscriptPdfService>();
        services.AddScoped<IMarketplaceService, MarketplaceService>();
        services.AddScoped<ISupportService, SupportService>();
        services.AddScoped<IAiCategorizationService, OpenAiCategorizationService>();
        services.AddScoped<IEmailService, EmailService>();

        return services;
    }
}

