using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class ReactivateStudentRequest
{
    [JsonPropertyName("Email")]
    public string? Email { get; set; }

    [JsonPropertyName("NewPassword")]
    public string? NewPassword { get; set; }
}
