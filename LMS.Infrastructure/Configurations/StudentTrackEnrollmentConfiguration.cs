using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class StudentTrackEnrollmentConfiguration : IEntityTypeConfiguration<StudentTrackEnrollment>
{
    public void Configure(EntityTypeBuilder<StudentTrackEnrollment> builder)
    {
        builder.ToTable("StudentTrackEnrollments");

        builder.HasKey(enrollment => enrollment.Id);

        // A student can be enrolled in a given track at most once.
        builder.HasIndex(enrollment => new { enrollment.StudentId, enrollment.TrackId })
               .IsUnique()
               .HasDatabaseName("UX_StudentTrackEnrollments_StudentId_TrackId");

        // Relationships are configured from this side only so the Phase 1 Student and Track
        // entities are not modified (no inverse navigation collections added to them).
        builder.HasOne(enrollment => enrollment.Student)
               .WithMany()
               .HasForeignKey(enrollment => enrollment.StudentId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(enrollment => enrollment.Track)
               .WithMany()
               .HasForeignKey(enrollment => enrollment.TrackId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
