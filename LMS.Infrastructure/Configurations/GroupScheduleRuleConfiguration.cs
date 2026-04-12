using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class GroupScheduleRuleConfiguration : IEntityTypeConfiguration<GroupScheduleRule>
{
    public void Configure(EntityTypeBuilder<GroupScheduleRule> builder)
    {
        builder.ToTable("GroupScheduleRules");

        builder.HasKey(rule => rule.Id);

        builder.Property(rule => rule.Created)
               .HasDefaultValueSql("now()");

        builder.HasOne(rule => rule.Group)
               .WithMany(group => group.ScheduleRules)
               .HasForeignKey(rule => rule.GroupId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(rule => rule.MainTeacher)
               .WithMany()
               .HasForeignKey(rule => rule.MainTeacherId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(rule => rule.Room)
               .WithMany()
               .HasForeignKey(rule => rule.RoomId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(rule => new { rule.GroupId, rule.DayOfWeek });
        builder.HasIndex(rule => new { rule.MainTeacherId, rule.DayOfWeek });
        builder.HasIndex(rule => new { rule.RoomId, rule.DayOfWeek });
        builder.HasIndex(rule => new { rule.ValidFrom, rule.ValidTo });
    }
}
