using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students");

        // Unique email scoped to non-deleted rows, so a soft-deleted student does not
        // block a new signup (or reactivation) using the same email.
        builder.HasIndex(student => student.Email)
               .IsUnique()
               .HasFilter("\"IsDeleted\" = false");

        // Keep the full FK index on GroupId (the partial active index below does not
        // serve GroupId lookups for graduated/disabled students or the Group SetNull fan-out).
        builder.HasIndex(student => student.GroupId);

        // Active (non-graduated, non-disabled) students by group — rankings/watchlist/lists.
        builder.HasIndex(student => new { student.GroupId, student.GraduatedAt })
               .HasFilter("\"GraduatedAt\" IS NULL AND \"Disabled\" IS NULL")
               .HasDatabaseName("IX_Students_GroupId_Active");

        builder.HasIndex(student => student.GraduatedAt)
               .HasDatabaseName("IX_Students_GraduatedAt");

        builder.HasIndex(student => student.Created)
               .HasDatabaseName("IX_Students_Created");

        builder.Property(s => s.IsFrozen).HasDefaultValue(false);
        builder.Property(s => s.IsOnAcademicLeave).HasDefaultValue(false);

        builder.HasOne(student => student.Group)
               .WithMany(group => group.Students)
               .HasForeignKey(student => student.GroupId)
               .IsRequired(false)
               .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(student => student.PaymentSchedules)
               .WithOne(ps => ps.Student)
               .HasForeignKey(ps => ps.StudentId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
