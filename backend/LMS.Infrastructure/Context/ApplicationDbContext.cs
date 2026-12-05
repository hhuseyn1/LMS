using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Context;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Student> Students { get; set; } = null!;
    public DbSet<Teacher> Teachers { get; set; } = null!;
    public DbSet<Manager> Managers { get; set; } = null!;
    public DbSet<Admin> Admins { get; set; } = null!;
    public DbSet<Session> Sessions { get; set; } = null!;
    public DbSet<Homework> Homeworks { get; set; } = null!;
    public DbSet<Group> Groups { get; set; } = null!;
    public DbSet<Faculty> Faculties { get; set; } = null!;
    public DbSet<Course> Courses { get; set; } = null!;
    public DbSet<Track> Tracks { get; set; } = null!;
    public DbSet<TrackCourse> TrackCourses { get; set; } = null!;
    public DbSet<StudentTrackEnrollment> StudentTrackEnrollments { get; set; } = null!;
    public DbSet<News> News { get; set; } = null!;
    public DbSet<HomeworkSubmission> HomeworkSubmissions { get; set; } = null!;
    public DbSet<GroupScheduleRule> GroupScheduleRules { get; set; } = null!;
    public DbSet<Lesson> Lessons { get; set; } = null!;
    public DbSet<LessonAttendance> LessonAttendances { get; set; } = null!;
    public DbSet<Room> Rooms { get; set; } = null!;
    public DbSet<Exam> Exams { get; set; } = null!;
    public DbSet<ExamSubmission> ExamSubmissions { get; set; } = null!;
    public DbSet<SupportTicket> SupportTickets { get; set; } = null!;
    public DbSet<SupportMessage> SupportMessages { get; set; } = null!;
    public DbSet<PaymentSchedule> PaymentSchedules { get; set; } = null!;
    public DbSet<PaymentInstallment> PaymentInstallments { get; set; } = null!;
    public DbSet<PaymentReminderLog> PaymentReminderLogs { get; set; } = null!;
    public DbSet<PaymentPlanType> PaymentPlanTypes { get; set; } = null!;
    public DbSet<AcademicLeave> AcademicLeaves { get; set; } = null!;
    public DbSet<StudentComment> StudentComments { get; set; } = null!;
    public DbSet<StudentGroupHistory> StudentGroupHistories { get; set; } = null!;
    public DbSet<GraduationSnapshot> GraduationSnapshots { get; set; } = null!;
    public DbSet<GraduationSnapshotCourse> GraduationSnapshotCourses { get; set; } = null!;
    public DbSet<TeacherReview> TeacherReviews { get; set; } = null!;
    public DbSet<GradeAudit> GradeAudits { get; set; } = null!;
    public DbSet<MarketItem> MarketItems { get; set; } = null!;
    public DbSet<MarketOrder> MarketOrders { get; set; } = null!;
    public DbSet<Quiz> Quizzes { get; set; } = null!;
    public DbSet<QuizQuestion> QuizQuestions { get; set; } = null!;
    public DbSet<QuizSession> QuizSessions { get; set; } = null!;
    public DbSet<QuizParticipant> QuizParticipants { get; set; } = null!;
    public DbSet<QuizAnswer> QuizAnswers { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
