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

        builder.HasIndex(history => history.StudentId)
               .IsUnique()
               .HasFilter("\"LeftAt\" IS NULL")
               .HasDatabaseName("UX_StudentGroupHistories_StudentId_Open");

        builder.HasIndex(history => history.JoinedAt)
               .HasDatabaseName("IX_StudentGroupHistories_JoinedAt");

        builder.HasOne(history => history.Student)
               .WithMany()
               .HasForeignKey(history => history.StudentId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(history => history.Group)
               .WithMany()
               .HasForeignKey(history => history.GroupId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}
