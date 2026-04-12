using LMS.Domain.Entities;
using LMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class HomeworkSubmissionConfiguration : IEntityTypeConfiguration<HomeworkSubmission>
{
    public void Configure(EntityTypeBuilder<HomeworkSubmission> builder)
    {
        builder.HasKey(submission => submission.Id);

        builder.Property(submission => submission.Status)
               .IsRequired()
               .HasDefaultValue(SubmissionStatus.Pending);

        builder.Property(submission => submission.File)
               .IsRequired()
               .HasMaxLength(500);

        builder.Property(submission => submission.Note)
               .HasMaxLength(1000);

        builder.HasOne(submission => submission.Homework)
               .WithMany(homework => homework.Submissions)
               .HasForeignKey(submission => submission.HomeworkId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(submission => submission.StudentId);
    }
}
