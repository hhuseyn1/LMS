using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LMS.Domain.Entities;

namespace LMS.Infrastructure.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(user => user.Id);

        builder.Property(user => user.Created)
               .HasDefaultValueSql("now()");

        builder.Property(user => user.Name)
               .IsRequired()
               .HasMaxLength(50);

        builder.Property(user => user.Surname)
               .IsRequired()
               .HasMaxLength(50);

        builder.Property(user => user.Patronymic)
               .HasMaxLength(50);

        builder.Property(user => user.Email)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(user => user.PhoneNumber)
               .HasMaxLength(30);

        builder.Property(user => user.Password)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(user => user.Role)
               .IsRequired();

        builder.HasMany(user => user.Sessions)
               .WithOne(session => session.User)
               .HasForeignKey(session => session.UserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}