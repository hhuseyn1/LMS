using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class GroupExtensions
{
    public static GroupModel MapToModel(this Group group) => new()
    {
        Id = group.Id,
        Name = group.Name,
        Students = group.Students?.Select(s => s.MapToModel()).ToList() ?? [],
        Teachers = group.Teachers?.Select(t => t.MapToModel()).ToList() ?? []
    };
}