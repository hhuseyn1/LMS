using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class LessonAttendanceConfiguration : IEntityTypeConfiguration<LessonAttendance>
{
    public void Configure(EntityTypeBuilder<LessonAttendance> builder)
    {
        builder.ToTable("LessonAttendances");

        builder.HasKey(attendance => new { attendance.LessonId, attendance.StudentId });

        builder.Property(attendance => attendance.Note)
               .HasMaxLength(1000);

        builder.HasOne(attendance => attendance.Lesson)
               .WithMany(lesson => lesson.Attendances)
               .HasForeignKey(attendance => attendance.LessonId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(attendance => attendance.Student)
               .WithMany(student => student.LessonAttendances)
               .HasForeignKey(attendance => attendance.StudentId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(attendance => attendance.StudentId);
        builder.HasIndex(attendance => attendance.LessonId);
    }
}
