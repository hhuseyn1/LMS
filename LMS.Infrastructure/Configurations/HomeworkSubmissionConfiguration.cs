using LMS.Domain.Entities;
using LMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class HomeworkSubmissionConfiguration : IEntityTypeConfiguration<HomeworkSubmission>
{
    public void Configure(EntityTypeBuilder<HomeworkSubmission> builder)
    {
        builder.ToTable("HomeworkSubmissions");

        builder.HasKey(submission => submission.Id);

        builder.Property(submission => submission.Status)
               .IsRequired()
               .HasDefaultValue(SubmissionStatus.Pending);

        builder.Property(submission => submission.File)
               .IsRequired()
               .HasMaxLength(500);

        builder.Property(submission => submission.Note)
               .HasMaxLength(1000);

        builder.Property(submission => submission.TeacherNote)
               .HasMaxLength(1000);

        builder.Property(submission => submission.RejectionReason)
               .HasMaxLength(500);

        builder.HasOne(submission => submission.Homework)
               .WithMany(homework => homework.Submissions)
               .HasForeignKey(submission => submission.HomeworkId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(submission => submission.Student)
               .WithMany()
               .HasForeignKey(submission => submission.StudentId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(submission => submission.GradedByTeacher)
               .WithMany()
               .HasForeignKey(submission => submission.GradedByTeacherId)
               .IsRequired(false)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(submission => submission.StudentId);

        builder.HasIndex(submission => new { submission.HomeworkId, submission.Status })
               .HasDatabaseName("IX_HomeworkSubmissions_HomeworkId_Status");

        // One submission per student per homework (DB-level guard against concurrent duplicates).
        builder.HasIndex(submission => new { submission.HomeworkId, submission.StudentId })
               .IsUnique()
               .HasDatabaseName("UX_HomeworkSubmissions_HomeworkId_StudentId");
    }
}
