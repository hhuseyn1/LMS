using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class ResetPasswordRequest
{
    [JsonPropertyName("NewPassword")]
    public string? NewPassword { get; set; }
}
