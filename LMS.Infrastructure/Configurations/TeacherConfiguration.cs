using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class TeacherConfiguration : IEntityTypeConfiguration<Teacher>
{
    public void Configure(EntityTypeBuilder<Teacher> builder)
    {
        builder.ToTable("Teachers");

        // Unique email scoped to non-deleted rows (symmetry with Student soft-delete;
        // protects re-use of an email if soft-delete is ever extended to Teachers).
        builder.HasIndex(teacher => teacher.Email)
               .IsUnique()
               .HasFilter("\"IsDeleted\" = false");

        builder.HasIndex(teacher => teacher.Created)
               .HasDatabaseName("IX_Teachers_Created");

        builder.HasMany(teacher => teacher.MyGroups)
               .WithMany(group => group.Teachers)
               .UsingEntity<Dictionary<string, object>>(
                   "TeacherGroups",
                   join => join.HasOne<Group>()
                               .WithMany()
                               .HasForeignKey("GroupId")
                               .OnDelete(DeleteBehavior.Cascade),
                   join => join.HasOne<Teacher>()
                               .WithMany()
                               .HasForeignKey("TeacherId")
                               .OnDelete(DeleteBehavior.Cascade),
                   join =>
                   {
                       join.HasKey("TeacherId", "GroupId");
                       join.ToTable("TeacherGroups");
                   });
    }
}
