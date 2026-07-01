using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class TrackCourseConfiguration : IEntityTypeConfiguration<TrackCourse>
{
    public void Configure(EntityTypeBuilder<TrackCourse> builder)
    {
        builder.ToTable("TrackCourses");

        builder.HasKey(trackCourse => trackCourse.Id);

        // A course referenced by a track must not be deleted out from under it.
        builder.HasOne(trackCourse => trackCourse.Course)
               .WithMany(course => course.TrackCourses)
               .HasForeignKey(trackCourse => trackCourse.CourseId)
               .OnDelete(DeleteBehavior.Restrict);

        // Ordering + membership are unique within a track.
        builder.HasIndex(trackCourse => new { trackCourse.TrackId, trackCourse.Order })
               .IsUnique()
               .HasDatabaseName("UX_TrackCourses_TrackId_Order");

        builder.HasIndex(trackCourse => new { trackCourse.TrackId, trackCourse.CourseId })
               .IsUnique()
               .HasDatabaseName("UX_TrackCourses_TrackId_CourseId");
    }
}
