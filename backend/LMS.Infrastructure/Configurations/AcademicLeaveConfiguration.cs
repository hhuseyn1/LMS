using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class AcademicLeaveConfiguration : IEntityTypeConfiguration<AcademicLeave>
{
    public void Configure(EntityTypeBuilder<AcademicLeave> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Reason).HasMaxLength(500);

        builder.HasOne(a => a.Student)
            .WithMany(s => s.AcademicLeaves)
            .HasForeignKey(a => a.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.CreatedBy)
            .WithMany()
            .HasForeignKey(a => a.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
