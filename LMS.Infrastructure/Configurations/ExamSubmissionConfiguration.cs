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

        // One row per attempt: a student may now have multiple submissions per exam, one per
        // AttemptNumber. The unique key is (Exam, Student, AttemptNumber) — a DB-level guard
        // against two concurrent submits claiming the same attempt number.
        builder.HasIndex(submission => new { submission.ExamId, submission.StudentId, submission.AttemptNumber })
               .IsUnique()
               .HasDatabaseName("UX_ExamSubmissions_ExamId_StudentId_AttemptNumber");
    }
}
