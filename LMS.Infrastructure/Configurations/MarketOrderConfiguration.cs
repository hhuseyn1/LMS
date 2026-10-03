using LMS.Domain.Entities;
using LMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class MarketOrderConfiguration : IEntityTypeConfiguration<MarketOrder>
{
    public void Configure(EntityTypeBuilder<MarketOrder> builder)
    {
        builder.ToTable("MarketOrders");

        builder.HasKey(order => order.Id);

        builder.Property(order => order.ItemName)
               .IsRequired()
               .HasMaxLength(150);

        builder.Property(order => order.Status)
               .IsRequired()
               .HasDefaultValue(MarketOrderStatus.Pending);

        builder.Property(order => order.Created)
               .HasDefaultValueSql("now()");

        builder.HasOne(order => order.Student)
               .WithMany()
               .HasForeignKey(order => order.StudentId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(order => order.Item)
               .WithMany(item => item.Orders)
               .HasForeignKey(order => order.ItemId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(order => new { order.StudentId, order.Status });
        builder.HasIndex(order => order.Status);
    }
}
