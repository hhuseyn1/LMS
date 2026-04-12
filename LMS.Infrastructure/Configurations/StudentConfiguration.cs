using LMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LMS.Infrastructure.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students");

        builder.HasIndex(student => student.Email).IsUnique();

        builder.Property(student => student.GraduatedAt);

        builder.HasOne(student => student.Group)
               .WithMany(group => group.Students)
               .HasForeignKey(student => student.GroupId)
               .IsRequired(false)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
