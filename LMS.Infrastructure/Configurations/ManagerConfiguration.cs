using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class ManagerConfiguration : IEntityTypeConfiguration<Manager>
{
    public void Configure(EntityTypeBuilder<Manager> builder)
    {
        builder.ToTable("Managers");

        builder.HasIndex(manager => manager.Email)
               .IsUnique()
               .HasFilter("\"IsDeleted\" = false");

        builder.HasIndex(manager => manager.Created)
               .HasDatabaseName("IX_Managers_Created");
    }
}
