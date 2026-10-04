using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class GradeAuditConfiguration : IEntityTypeConfiguration<GradeAudit>
{
    public void Configure(EntityTypeBuilder<GradeAudit> builder)
    {
        builder.ToTable("GradeAudits");

        builder.HasKey(audit => audit.Id);

        builder.Property(audit => audit.Reason)
               .HasMaxLength(200);

        builder.Property(audit => audit.Created)
               .HasDefaultValueSql("now()");

        builder.HasIndex(audit => new { audit.StudentId, audit.Created });
    }
}
