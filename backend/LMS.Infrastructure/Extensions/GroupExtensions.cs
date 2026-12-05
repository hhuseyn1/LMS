using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class GroupExtensions
{
    public static GroupModel MapToModel(this Group group) => new()
    {
        Id = group.Id,
        Name = group.Name,
        Students = group.Students?.Select(student => student.MapToModel()).ToList() ?? [],
        Teachers = group.Teachers?.Select(teacher => teacher.MapToModel()).ToList() ?? [],
        IsDefault = group.IsDefault,
        MaxStudent = group.MaxStudent,
        FacultyId = group.FacultyId,
        FacultyName = group.Faculty?.Name,
        CourseId = group.CourseId,
        CourseName = group.Course?.Name
    };
}