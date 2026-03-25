using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.ToTable("Session");

        builder.HasKey(session => session.Id);

        builder.Property(session => session.Created).HasDefaultValueSql("now()");

        builder
            .HasOne(session => session.User)
            .WithMany(user => user.Sessions)
            .HasForeignKey(questionnaire => questionnaire.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}