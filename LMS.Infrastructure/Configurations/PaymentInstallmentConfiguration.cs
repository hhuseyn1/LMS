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

        builder.Property(installment => installment.ReminderSentWeek).HasDefaultValue(false);
        builder.Property(installment => installment.ReminderSentDay).HasDefaultValue(false);
    }
}
