using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class ManagerConfiguration : IEntityTypeConfiguration<Manager>
{
    public void Configure(EntityTypeBuilder<Manager> builder)
    {
        builder.ToTable("Managers");

        // Unique email scoped to non-deleted rows (symmetry with Student soft-delete;
        // protects re-use of an email if soft-delete is ever extended to Managers).
        builder.HasIndex(manager => manager.Email)
               .IsUnique()
               .HasFilter("\"IsDeleted\" = false");

        builder.HasIndex(manager => manager.Created)
               .HasDatabaseName("IX_Managers_Created");
    }
}
