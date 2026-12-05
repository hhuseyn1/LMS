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

        builder.HasIndex(snapshot => snapshot.StudentId)
               .IsUnique()
               .HasDatabaseName("UX_GraduationSnapshots_StudentId");

        builder.HasOne(snapshot => snapshot.Student)
               .WithMany()
               .HasForeignKey(snapshot => snapshot.StudentId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(snapshot => snapshot.Courses)
               .WithOne(course => course.GraduationSnapshot)
               .HasForeignKey(course => course.GraduationSnapshotId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
