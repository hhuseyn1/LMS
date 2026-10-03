using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class MarketItemConfiguration : IEntityTypeConfiguration<MarketItem>
{
    public void Configure(EntityTypeBuilder<MarketItem> builder)
    {
        builder.ToTable("MarketItems", table =>
        {
            table.HasCheckConstraint("CK_MarketItems_Price", "\"Price\" > 0");
            table.HasCheckConstraint("CK_MarketItems_Stock", "\"Stock\" IS NULL OR \"Stock\" >= 0");
        });

        builder.HasKey(item => item.Id);

        builder.Property(item => item.Name)
               .IsRequired()
               .HasMaxLength(150);

        builder.Property(item => item.Description)
               .HasMaxLength(1000);

        builder.Property(item => item.ImageUrl)
               .HasMaxLength(500);

        builder.Property(item => item.IsActive)
               .IsRequired()
               .HasDefaultValue(true);

        builder.Property(item => item.Created)
               .HasDefaultValueSql("now()");
    }
}
