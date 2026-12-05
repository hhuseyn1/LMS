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

        builder.HasIndex(enrollment => new { enrollment.StudentId, enrollment.TrackId })
               .IsUnique()
               .HasDatabaseName("UX_StudentTrackEnrollments_StudentId_TrackId");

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
