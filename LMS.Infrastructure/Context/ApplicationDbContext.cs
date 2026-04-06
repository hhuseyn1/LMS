using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Context;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<User> AllUsers { get; set; } = null!;
    public DbSet<Student> Students { get; set; } = null!;
    public DbSet<Teacher> Teachers { get; set; } = null!;
    public DbSet<Manager> Managers { get; set; } = null!;
    public DbSet<Admin> Admins { get; set; } = null!;
    public DbSet<Session> Sessions { get; set; } = null!;
    public DbSet<Homework> Homeworks { get; set; } = null!;
    public DbSet<Group> Groups { get; set; } = null!;
    public DbSet<News> News { get; set; } = null!;
    public DbSet<HomeworkSubmission> HomeworkSubmissions { get; set; } = null!;
    public DbSet<GroupScheduleRule> GroupScheduleRules { get; set; } = null!;
    public DbSet<Lesson> Lessons { get; set; } = null!;
    public DbSet<LessonAttendance> LessonAttendances { get; set; } = null!;
    public DbSet<Room> Rooms { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>().UseTpcMappingStrategy();

        modelBuilder.Entity<Group>(entity =>
        {
            entity.ToTable("Groups");

            entity.HasKey(g => g.Id);

            entity.Property(g => g.Name)
                  .IsRequired()
                  .HasMaxLength(200);

            entity.HasMany(g => g.ScheduleRules)
                  .WithOne(r => r.Group)
                  .HasForeignKey(r => r.GroupId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(g => g.Lessons)
                  .WithOne(l => l.Group)
                  .HasForeignKey(l => l.GroupId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.ToTable("Students");

            entity.HasIndex(s => s.Email).IsUnique();

            entity.HasOne(s => s.Group)
                  .WithMany(g => g.Students)
                  .HasForeignKey(s => s.GroupId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Teacher>(entity =>
        {
            entity.ToTable("Teachers");

            entity.HasIndex(t => t.Email).IsUnique();

            entity.HasMany(t => t.MyGroups)
                  .WithMany(g => g.Teachers)
                  .UsingEntity<Dictionary<string, object>>(
                      "TeacherGroups",
                      j => j.HasOne<Group>()
                            .WithMany()
                            .HasForeignKey("GroupId")
                            .OnDelete(DeleteBehavior.Cascade),
                      j => j.HasOne<Teacher>()
                            .WithMany()
                            .HasForeignKey("TeacherId")
                            .OnDelete(DeleteBehavior.Cascade),
                      j =>
                      {
                          j.HasKey("TeacherId", "GroupId");
                          j.ToTable("TeacherGroups");
                      });
        });

        modelBuilder.Entity<Manager>(entity =>
        {
            entity.ToTable("Managers");
            entity.HasIndex(m => m.Email).IsUnique();
        });

        modelBuilder.Entity<Admin>(entity =>
        {
            entity.ToTable("Admins");
            entity.HasIndex(a => a.Email).IsUnique();
        });

        modelBuilder.Entity<Homework>(entity =>
        {
            entity.HasOne(h => h.Group)
                  .WithMany(g => g.Homeworks)
                  .HasForeignKey(h => h.GroupId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Session>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.HasIndex(s => s.UserId);
            entity.HasIndex(s => s.Expires);

            entity.HasOne(s => s.User)
                  .WithMany(u => u.Sessions)
                  .HasForeignKey(s => s.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<HomeworkSubmission>(entity =>
        {
            entity.HasOne(hs => hs.Homework)
                  .WithMany(h => h.Submissions)
                  .HasForeignKey(hs => hs.HomeworkId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(hs => hs.StudentId);
        });

        modelBuilder.Entity<GroupScheduleRule>(entity =>
        {
            entity.ToTable("GroupScheduleRules");

            entity.HasKey(r => r.Id);

            entity.HasOne(r => r.Group)
                  .WithMany(g => g.ScheduleRules)
                  .HasForeignKey(r => r.GroupId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.MainTeacher)
                  .WithMany()
                  .HasForeignKey(r => r.MainTeacherId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Room)
                  .WithMany()
                  .HasForeignKey(r => r.RoomId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => new { r.GroupId, r.DayOfWeek });
            entity.HasIndex(r => new { r.MainTeacherId, r.DayOfWeek });
            entity.HasIndex(r => new { r.RoomId, r.DayOfWeek });
            entity.HasIndex(r => new { r.ValidFrom, r.ValidTo });
        });

        modelBuilder.Entity<Lesson>(entity =>
        {
            entity.ToTable("Lessons");

            entity.HasKey(l => l.Id);

            entity.HasOne(l => l.Group)
                  .WithMany(g => g.Lessons)
                  .HasForeignKey(l => l.GroupId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(l => l.MainTeacher)
                  .WithMany()
                  .HasForeignKey(l => l.MainTeacherId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.SubstituteTeacher)
                  .WithMany()
                  .HasForeignKey(l => l.SubstituteTeacherId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.ScheduleRule)
                  .WithMany(r => r.Lessons)
                  .HasForeignKey(l => l.ScheduleRuleId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(l => l.Room)
                 .WithMany(r => r.Lessons)
                 .HasForeignKey(l => l.RoomId)
                 .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(l => new { l.Date, l.GroupId });
            entity.HasIndex(l => new { l.Date, l.MainTeacherId });
            entity.HasIndex(l => new { l.Date, l.SubstituteTeacherId });
            entity.HasIndex(l => new { l.Date, l.RoomId });
        });

        modelBuilder.Entity<LessonAttendance>(entity =>
        {
            entity.ToTable("LessonAttendances");

            entity.HasKey(attendance => new { attendance.LessonId, attendance.StudentId });

            entity.Property(attendance => attendance.Note)
                .HasMaxLength(1000);

            entity.HasOne(attendance => attendance.Lesson)
                .WithMany(lesson => lesson.Attendances)
                .HasForeignKey(attendance => attendance.LessonId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(attendance => attendance.Student)
                .WithMany(student => student.LessonAttendances)
                .HasForeignKey(attendance => attendance.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(attendance => attendance.StudentId);
            entity.HasIndex(attendance => attendance.LessonId);
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.ToTable("Rooms");

            entity.HasKey(r => r.Id);

            entity.Property(r => r.Name)
                  .IsRequired()
                  .HasMaxLength(100);

            entity.HasMany(r => r.Lessons)
                  .WithOne(l => l.Room)
                  .HasForeignKey(l => l.RoomId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}