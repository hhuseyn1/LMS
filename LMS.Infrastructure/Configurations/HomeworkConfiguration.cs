using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class HomeworkConfiguration : IEntityTypeConfiguration<Homework>
{
    public void Configure(EntityTypeBuilder<Homework> builder)
    {
        builder.ToTable("Homeworks");

        builder.HasKey(homework => homework.Id);

        builder.Property(homework => homework.Created)
               .HasDefaultValueSql("now()");

        builder.Property(homework => homework.Title)
               .IsRequired()
               .HasMaxLength(200);

        builder.Property(homework => homework.Comment)
               .HasMaxLength(1000);

        builder.Property(homework => homework.File)
               .IsRequired()
               .HasMaxLength(500);

        builder.Property(homework => homework.Banner)
               .HasMaxLength(500);

        builder.Property(homework => homework.Deadline)
               .IsRequired();

        builder.HasOne(homework => homework.Group)
               .WithMany(group => group.Homeworks)
               .HasForeignKey(homework => homework.GroupId)
               .OnDelete(DeleteBehavior.Cascade);

        // Restrict (not the convention default Cascade): deleting a teacher must never silently
        // wipe the homeworks they authored and the student submissions to them. Mirrors every
        // other Teacher relationship; TeacherService guards this with a clear message.
        builder.HasOne(homework => homework.CreatedByTeacher)
               .WithMany()
               .HasForeignKey(homework => homework.CreatedByTeacherId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
