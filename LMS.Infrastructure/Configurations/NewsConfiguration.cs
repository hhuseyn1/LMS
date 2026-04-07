using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class NewsConfiguration : IEntityTypeConfiguration<News>
{
    public void Configure(EntityTypeBuilder<News> builder)
    {
        builder.ToTable("News");

        builder.HasKey(news => news.Id);

        builder.Property(news => news.Created)
               .HasDefaultValueSql("now()");

        builder.Property(news => news.Title)
               .IsRequired()
               .HasMaxLength(200);

        builder.Property(news => news.Description)
               .IsRequired()
               .HasMaxLength(2000);

        builder.Property(news => news.Banner)
               .HasMaxLength(500);
    }
}
