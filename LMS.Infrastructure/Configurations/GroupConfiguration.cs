using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class GroupConfiguration : IEntityTypeConfiguration<Group>
{
    public void Configure(EntityTypeBuilder<Group> builder)
    {
        builder.ToTable("Groups");

        builder.HasKey(group => group.Id);

        builder.Property(group => group.Name)
               .IsRequired()
               .HasMaxLength(200);

        builder.Property(group => group.IsDefault)
               .IsRequired()
               .HasDefaultValue(false);

        builder.Property(group => group.MaxStudent)
               .IsRequired()
               .HasDefaultValue(30);

        builder.Property(group => group.IsDeleted)
               .IsRequired()
               .HasDefaultValue(false);

        builder.HasQueryFilter(group => !group.IsDeleted);

        builder.HasIndex(group => group.IsDefault)
               .IsUnique()
               .HasFilter("\"IsDefault\" = TRUE");

        builder.HasIndex(group => group.Created)
               .HasDatabaseName("IX_Groups_Created");

        builder.HasMany(group => group.ScheduleRules)
               .WithOne(rule => rule.Group)
               .HasForeignKey(rule => rule.GroupId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(group => group.Lessons)
               .WithOne(lesson => lesson.Group)
               .HasForeignKey(lesson => lesson.GroupId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
