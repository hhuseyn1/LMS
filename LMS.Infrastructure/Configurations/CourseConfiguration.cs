using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable("Courses");

        builder.HasKey(course => course.Id);

        builder.Property(course => course.Name)
               .IsRequired()
               .HasMaxLength(200);

        builder.Property(course => course.Description)
               .HasMaxLength(1000);

        builder.Property(course => course.IsActive)
               .IsRequired()
               .HasDefaultValue(true);

        // Groups deliver a course; deleting a course detaches its groups (no cascade).
        builder.HasMany(course => course.Groups)
               .WithOne(group => group.Course)
               .HasForeignKey(group => group.CourseId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}
