using LMS.Domain.Enums;
using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class UserModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Name")]
    public string? Name { get; set; }

    [JsonPropertyName("Surname")]
    public string? Surname { get; set; }

    [JsonPropertyName("Patronymic")]
    public string? Patronymic { get; set; }

    [JsonPropertyName("Email")]
    public string? Email { get; set; } 

    [JsonPropertyName("PhoneNumber")]
    public string? PhoneNumber { get; set; }

    [JsonPropertyName("PhotoUrl")]
    public string? PhotoUrl { get; set; }

    [JsonPropertyName("Role")]
    public Roles Role { get; set; }

    [JsonPropertyName("Disabled")]
    public DateTime? Disabled { get; set; }

    [JsonPropertyName("IsFrozen")]
    public bool IsFrozen { get; set; }

    [JsonPropertyName("IsOnAcademicLeave")]
    public bool IsOnAcademicLeave { get; set; }
}
