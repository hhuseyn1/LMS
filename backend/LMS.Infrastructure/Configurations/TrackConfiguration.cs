using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class TrackConfiguration : IEntityTypeConfiguration<Track>
{
    public void Configure(EntityTypeBuilder<Track> builder)
    {
        builder.ToTable("Tracks");

        builder.HasKey(track => track.Id);

        builder.Property(track => track.Name)
               .IsRequired()
               .HasMaxLength(200);

        builder.Property(track => track.Description)
               .HasMaxLength(1000);

        builder.Property(track => track.IsActive)
               .IsRequired()
               .HasDefaultValue(true);

        builder.HasMany(track => track.Courses)
               .WithOne(trackCourse => trackCourse.Track)
               .HasForeignKey(trackCourse => trackCourse.TrackId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
