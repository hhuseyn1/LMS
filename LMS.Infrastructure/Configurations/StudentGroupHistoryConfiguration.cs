using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class StudentGroupHistoryConfiguration : IEntityTypeConfiguration<StudentGroupHistory>
{
    public void Configure(EntityTypeBuilder<StudentGroupHistory> builder)
    {
        builder.ToTable("StudentGroupHistories");

        builder.HasKey(history => history.Id);

        // At most one open membership (LeftAt IS NULL) per student at any time.
        builder.HasIndex(history => history.StudentId)
               .IsUnique()
               .HasFilter("\"LeftAt\" IS NULL")
               .HasDatabaseName("UX_StudentGroupHistories_StudentId_Open");

        builder.HasIndex(history => history.JoinedAt)
               .HasDatabaseName("IX_StudentGroupHistories_JoinedAt");

        // Relationships are configured from this side only so the existing Student and Group
        // entities are not modified (no inverse navigation collections added to them).
        builder.HasOne(history => history.Student)
               .WithMany()
               .HasForeignKey(history => history.StudentId)
               .OnDelete(DeleteBehavior.Cascade);

        // Group deletion must not erase history — just null the reference so the window survives.
        builder.HasOne(history => history.Group)
               .WithMany()
               .HasForeignKey(history => history.GroupId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}
