using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class PaymentScheduleConfiguration : IEntityTypeConfiguration<PaymentSchedule>
{
    public void Configure(EntityTypeBuilder<PaymentSchedule> builder)
    {
        builder.ToTable("PaymentSchedules");

        builder.HasKey(ps => ps.Id);

        builder.Property(ps => ps.Description).HasMaxLength(500);

        builder.HasOne(ps => ps.CreatedBy)
               .WithMany()
               .HasForeignKey(ps => ps.CreatedById)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(ps => ps.Installments)
               .WithOne(i => i.PaymentSchedule)
               .HasForeignKey(i => i.PaymentScheduleId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
