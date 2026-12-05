using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class SupportMessageConfiguration : IEntityTypeConfiguration<SupportMessage>
{
    public void Configure(EntityTypeBuilder<SupportMessage> builder)
    {
        builder.ToTable("SupportMessages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Content)
               .IsRequired()
               .HasMaxLength(2000);

        builder.Property(m => m.SenderName)
               .IsRequired()
               .HasMaxLength(150);

        builder.Property(m => m.SentAt)
               .HasDefaultValueSql("now()");

        builder.HasIndex(m => m.TicketId);
    }
}
