using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class GraduationSnapshotCourseConfiguration : IEntityTypeConfiguration<GraduationSnapshotCourse>
{
    public void Configure(EntityTypeBuilder<GraduationSnapshotCourse> builder)
    {
        builder.ToTable("GraduationSnapshotCourses");

        builder.HasKey(course => course.Id);

        builder.Property(course => course.CourseName)
               .IsRequired()
               .HasMaxLength(200);

        // CourseId is a plain value, intentionally not an FK — see GraduationSnapshotCourse.
        builder.HasIndex(course => course.GraduationSnapshotId)
               .HasDatabaseName("IX_GraduationSnapshotCourses_GraduationSnapshotId");
    }
}
