using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LMS.Domain.Entities;

namespace LMS.Infrastructure.Configurations;

public class HomeworkSubmissionConfiguration : IEntityTypeConfiguration<HomeworkSubmission>
{
    public void Configure(EntityTypeBuilder<HomeworkSubmission> builder)
    {
        builder.ToTable("HomeworkSubmissions");

        builder.HasKey(submission => submission.Id);

        builder.Property(submission => submission.File)
               .IsRequired()
               .HasMaxLength(500);

        builder.Property(submission => submission.Note)
               .HasMaxLength(1000);

        builder.HasOne(submission => submission.Homework)
               .WithMany(homework => homework.Submissions)
               .HasForeignKey(submission => submission.HomeworkId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(submission => submission.Student)
               .WithMany()
               .HasForeignKey(submission => submission.StudentId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}