using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class PaymentInstallmentConfiguration : IEntityTypeConfiguration<PaymentInstallment>
{
    public void Configure(EntityTypeBuilder<PaymentInstallment> builder)
    {
        builder.ToTable("PaymentInstallments");

        builder.HasKey(installment => installment.Id);

        builder.Property(installment => installment.Amount).HasPrecision(18, 2);

        builder.Property(installment => installment.Label).HasMaxLength(200);

        builder.Property(installment => installment.StripeSessionId).HasMaxLength(300);

        builder.Property(installment => installment.CancelReason).HasMaxLength(500);

        builder.Property(installment => installment.ReminderSentWeek).HasDefaultValue(false);
        builder.Property(installment => installment.ReminderSentDay).HasDefaultValue(false);

        // Partial index for the reminder job's hot path (unpaid installments by due date).
        builder.HasIndex(installment => new { installment.DueDate, installment.PaidAt })
               .HasFilter("\"PaidAt\" IS NULL")
               .HasDatabaseName("IX_PaymentInstallments_DueDate_Unpaid");

        builder.HasIndex(installment => installment.OverdueReminderSentAt)
               .HasDatabaseName("IX_PaymentInstallments_OverdueReminderSentAt");
    }
}
