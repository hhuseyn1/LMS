using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class PaymentInstallmentConfiguration : IEntityTypeConfiguration<PaymentInstallment>
{
    public void Configure(EntityTypeBuilder<PaymentInstallment> builder)
    {
        builder.ToTable("PaymentInstallments");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Amount).HasPrecision(18, 2);

        builder.Property(i => i.Label).HasMaxLength(200);

        builder.Property(i => i.StripeSessionId).HasMaxLength(300);

        builder.Property(i => i.ReminderSentWeek).HasDefaultValue(false);
        builder.Property(i => i.ReminderSentDay).HasDefaultValue(false);
    }
}
