using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class ExamSubmissionConfiguration : IEntityTypeConfiguration<ExamSubmission>
{
    public void Configure(EntityTypeBuilder<ExamSubmission> builder)
    {
        builder.ToTable("ExamSubmissions");

        builder.HasKey(submission => submission.Id);

        builder.Property(submission => submission.Created)
               .HasDefaultValueSql("now()");

        builder.Property(submission => submission.FilePath)
               .IsRequired()
               .HasMaxLength(500);

        builder.Property(submission => submission.FileVersion)
               .HasDefaultValue(1);

        // PostgreSQL's own row version: a save fails if the row changed since it was read.
        builder.Property<uint>("xmin").IsRowVersion();

        builder.Property(submission => submission.Note)
               .HasMaxLength(1000);

        builder.Property(submission => submission.TeacherNote)
               .HasMaxLength(1000);

        builder.HasOne(submission => submission.Student)
               .WithMany(student => student.ExamSubmissions)
               .HasForeignKey(submission => submission.StudentId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(submission => submission.GradedByTeacher)
               .WithMany(teacher => teacher.GradedExamSubmissions)
               .HasForeignKey(submission => submission.GradedByTeacherId)
               .IsRequired(false)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(submission => new { submission.ExamId, submission.Grade })
               .HasDatabaseName("IX_ExamSubmissions_ExamId_Grade");

        builder.HasIndex(submission => new { submission.ExamId, submission.StudentId, submission.AttemptNumber })
               .IsUnique()
               .HasDatabaseName("UX_ExamSubmissions_ExamId_StudentId_AttemptNumber");
    }
}
