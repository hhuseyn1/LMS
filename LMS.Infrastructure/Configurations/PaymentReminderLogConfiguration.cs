using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class PaymentReminderLogConfiguration : IEntityTypeConfiguration<PaymentReminderLog>
{
    public void Configure(EntityTypeBuilder<PaymentReminderLog> builder)
    {
        builder.ToTable("PaymentReminderLogs");

        builder.HasKey(log => log.Id);

        builder.HasOne(log => log.PaymentInstallment)
               .WithMany()
               .HasForeignKey(log => log.PaymentInstallmentId)
               .OnDelete(DeleteBehavior.Cascade);

        // Idempotency guarantee: at most one reminder of a given type per installment.
        builder.HasIndex(log => new { log.PaymentInstallmentId, log.ReminderType })
               .IsUnique()
               .HasDatabaseName("IX_PaymentReminderLogs_Installment_Type");
    }
}
