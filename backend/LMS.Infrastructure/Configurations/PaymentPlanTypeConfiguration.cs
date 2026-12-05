using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class PaymentPlanTypeConfiguration : IEntityTypeConfiguration<PaymentPlanType>
{
    public void Configure(EntityTypeBuilder<PaymentPlanType> builder)
    {
        builder.ToTable("PaymentPlanTypes");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.IntervalMonths).IsRequired();
        builder.Property(p => p.TotalDurationMonths).IsRequired();
        builder.Property(p => p.DiscountPercentage).HasPrecision(5, 2);
        builder.Property(p => p.Description).HasMaxLength(500);
        builder.Property(p => p.IsActive).HasDefaultValue(true);
    }
}
