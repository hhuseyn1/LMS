using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms");

        builder.HasKey(room => room.Id);

        builder.Property(room => room.Name)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(room => room.IsAvailable)
               .IsRequired()
               .HasDefaultValue(true);

        builder.Property(room => room.Created)
               .HasDefaultValueSql("now()");

        builder.HasMany(room => room.Lessons)
               .WithOne(lesson => lesson.Room)
               .HasForeignKey(lesson => lesson.RoomId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
