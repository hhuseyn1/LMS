using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class LoginRequest
{
    [JsonPropertyName("Email")]
    public string? Email { get; set; }

    [JsonPropertyName("Password")]
    public string? Password { get; set; }
}