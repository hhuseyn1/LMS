using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class PaymentScheduleConfiguration : IEntityTypeConfiguration<PaymentSchedule>
{
    public void Configure(EntityTypeBuilder<PaymentSchedule> builder)
    {
        builder.ToTable("PaymentSchedules");

        builder.HasKey(paymentSchedule => paymentSchedule.Id);

        builder.Property(paymentSchedule => paymentSchedule.Description).HasMaxLength(500);

        builder.HasOne(paymentSchedule => paymentSchedule.CreatedBy)
               .WithMany()
               .HasForeignKey(paymentSchedule => paymentSchedule.CreatedById)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(paymentSchedule => paymentSchedule.Installments)
               .WithOne(installment => installment.PaymentSchedule)
               .HasForeignKey(installment => installment.PaymentScheduleId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
