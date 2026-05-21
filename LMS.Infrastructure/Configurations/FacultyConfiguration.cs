using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class FacultyConfiguration : IEntityTypeConfiguration<Faculty>
{
    public void Configure(EntityTypeBuilder<Faculty> builder)
    {
        builder.ToTable("Faculties");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.Name)
               .IsRequired()
               .HasMaxLength(200);

        builder.Property(f => f.BasePrice)
               .HasPrecision(18, 2);

        builder.HasMany(f => f.Groups)
               .WithOne(g => g.Faculty)
               .HasForeignKey(g => g.FacultyId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}
