using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class GraduationSnapshotConfiguration : IEntityTypeConfiguration<GraduationSnapshot>
{
    public void Configure(EntityTypeBuilder<GraduationSnapshot> builder)
    {
        builder.ToTable("GraduationSnapshots");

        builder.HasKey(snapshot => snapshot.Id);

        // One graduation snapshot per student (graduation is one-way and single).
        builder.HasIndex(snapshot => snapshot.StudentId)
               .IsUnique()
               .HasDatabaseName("UX_GraduationSnapshots_StudentId");

        // Configured from this side only so the Student entity is not modified.
        builder.HasOne(snapshot => snapshot.Student)
               .WithMany()
               .HasForeignKey(snapshot => snapshot.StudentId)
               .OnDelete(DeleteBehavior.Cascade);

        // TrackId is stored without a foreign key: the snapshot must survive independently of
        // the live track definition. The track name is resolved on read for display only.

        builder.HasMany(snapshot => snapshot.Courses)
               .WithOne(course => course.GraduationSnapshot)
               .HasForeignKey(course => course.GraduationSnapshotId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
