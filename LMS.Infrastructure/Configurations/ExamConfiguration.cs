using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class ExamConfiguration : IEntityTypeConfiguration<Exam>
{
    public void Configure(EntityTypeBuilder<Exam> builder)
    {
        builder.ToTable("Exams");

        builder.HasKey(exam => exam.Id);

        builder.Property(exam => exam.Created)
               .HasDefaultValueSql("now()");

        builder.Property(exam => exam.Title)
               .IsRequired()
               .HasMaxLength(200);

        builder.Property(exam => exam.Deadline)
               .IsRequired();

        builder.Property(exam => exam.ExamProjectGuidePath)
               .HasMaxLength(500);

        builder.Property(exam => exam.ExamProjectGuideOriginalFileName)
               .HasMaxLength(260);

        builder.Property(exam => exam.ExamProjectGuideContentType)
               .HasMaxLength(128);

        builder.HasOne(exam => exam.Group)
               .WithMany(group => group.Exams)
               .HasForeignKey(exam => exam.GroupId)
               .OnDelete(DeleteBehavior.Cascade);

        // The Admin/Manager who created the exam. User is TPC-mapped, so no DB-level FK
        // constraint is produced (no single Users table); this adds the navigation, a Restrict
        // model relationship (never cascade), and a supporting index on CreatedByUserId.
        // Referential integrity is enforced in the service layer (ManagerService delete guard).
        builder.HasOne(exam => exam.CreatedBy)
               .WithMany()
               .HasForeignKey(exam => exam.CreatedByUserId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(exam => exam.Submissions)
               .WithOne(submission => submission.Exam)
               .HasForeignKey(submission => submission.ExamId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
