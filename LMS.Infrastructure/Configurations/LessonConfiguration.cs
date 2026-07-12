using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class LessonConfiguration : IEntityTypeConfiguration<Lesson>
{
    public void Configure(EntityTypeBuilder<Lesson> builder)
    {
        builder.ToTable("Lessons");

        builder.HasKey(lesson => lesson.Id);

        builder.Property(lesson => lesson.IsCancelled)
               .IsRequired()
               .HasDefaultValue(false);

        builder.Property(lesson => lesson.Note)
               .HasMaxLength(1000);

        builder.Property(lesson => lesson.Topic)
               .HasMaxLength(500);

        builder.Property(lesson => lesson.Created)
               .HasDefaultValueSql("now()");

        builder.HasOne(lesson => lesson.Group)
               .WithMany(group => group.Lessons)
               .HasForeignKey(lesson => lesson.GroupId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(lesson => lesson.MainTeacher)
               .WithMany()
               .HasForeignKey(lesson => lesson.MainTeacherId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(lesson => lesson.SubstituteTeacher)
               .WithMany()
               .HasForeignKey(lesson => lesson.SubstituteTeacherId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(lesson => lesson.ScheduleRule)
               .WithMany(rule => rule.Lessons)
               .HasForeignKey(lesson => lesson.ScheduleRuleId)
               .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(lesson => lesson.Room)
               .WithMany(room => room.Lessons)
               .HasForeignKey(lesson => lesson.RoomId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(lesson => new { lesson.Date, lesson.GroupId, lesson.IsCancelled })
               .HasDatabaseName("IX_Lessons_Date_GroupId_IsCancelled");
        builder.HasIndex(lesson => new { lesson.Date, lesson.MainTeacherId });
        builder.HasIndex(lesson => new { lesson.Date, lesson.SubstituteTeacherId });
        builder.HasIndex(lesson => new { lesson.Date, lesson.RoomId });
    }
}
