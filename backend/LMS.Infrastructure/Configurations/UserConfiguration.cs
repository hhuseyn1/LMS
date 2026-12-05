using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.UseTpcMappingStrategy();

        builder.HasKey(user => user.Id);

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

        builder.Property(user => user.PhotoUrl)
               .HasMaxLength(500);

        builder.Property(user => user.Password)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(user => user.Role)
               .IsRequired();

        builder.Property(user => user.Disabled)
               .IsRequired(false);

        builder.Property(user => user.IsDeleted)
               .IsRequired()
               .HasDefaultValue(false);

        builder.Property(user => user.Created)
               .HasDefaultValueSql("now()");

        builder.HasQueryFilter(user => !user.IsDeleted);
    }
}
