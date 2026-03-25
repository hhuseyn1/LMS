using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LMS.Domain.Entities;

namespace LMS.Infrastructure.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students");

        builder.HasOne(student => student.Group)
               .WithMany(group => group.Students)
               .HasForeignKey(student => student.GroupId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}