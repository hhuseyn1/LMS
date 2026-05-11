using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class SupportTicketConfiguration : IEntityTypeConfiguration<SupportTicket>
{
    public void Configure(EntityTypeBuilder<SupportTicket> builder)
    {
        builder.ToTable("SupportTickets");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.CreatorName)
               .IsRequired()
               .HasMaxLength(150);

        builder.Property(t => t.CreatorRole)
               .HasConversion<string>()
               .HasMaxLength(20);

        builder.Property(t => t.Title)
               .IsRequired()
               .HasMaxLength(200);

        builder.Property(t => t.InitialMessage)
               .IsRequired()
               .HasMaxLength(2000);

        builder.Property(t => t.CreatedAt)
               .HasDefaultValueSql("now()");

        builder.Property(t => t.Category)
               .HasConversion<string>()
               .HasMaxLength(50);

        builder.Property(t => t.Status)
               .HasConversion<string>()
               .HasMaxLength(20);

        builder.HasMany(t => t.Messages)
               .WithOne(m => m.Ticket)
               .HasForeignKey(m => m.TicketId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(t => t.CreatorId);
        builder.HasIndex(t => t.Status);
        builder.HasIndex(t => t.Category);
    }
}
