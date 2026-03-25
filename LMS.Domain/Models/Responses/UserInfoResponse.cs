using LMS.Domain.Enums;

namespace LMS.Domain.Models.Responses;

public class UserInfoResponse
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public Roles Role { get; set; }
}
