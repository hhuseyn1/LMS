using LMS.Domain.Models;

namespace LMS.Admin.Models;

public class GroupTableItem(GroupModel group)
{
    public Guid Id { get; set; } = group.Id;
    public string? Name { get; set; } = group.Name;
    public string? FacultyName { get; set; } = group.FacultyName;
    public int StudentCount { get; set; } = group.Students?.Count ?? 0;
}