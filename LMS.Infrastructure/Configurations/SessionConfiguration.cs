using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.HasKey(session => session.Id);

        builder.Property(session => session.Created)
               .HasDefaultValueSql("now()");

        builder.HasIndex(session => session.UserId);
        builder.HasIndex(session => session.Expires);

        builder.HasOne(session => session.User)
               .WithMany(user => user.Sessions)
               .HasForeignKey(session => session.UserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
