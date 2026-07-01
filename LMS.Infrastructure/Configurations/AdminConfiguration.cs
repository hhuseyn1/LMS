using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class AdminConfiguration : IEntityTypeConfiguration<Admin>
{
    public void Configure(EntityTypeBuilder<Admin> builder)
    {
        builder.ToTable("Admins");

        // Unique email scoped to non-deleted rows (symmetry with Student soft-delete;
        // protects re-use of an email if soft-delete is ever extended to Admins).
        builder.HasIndex(admin => admin.Email)
               .IsUnique()
               .HasFilter("\"IsDeleted\" = false");
    }
}
