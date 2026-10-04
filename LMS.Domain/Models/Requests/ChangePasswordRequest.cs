using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class ChangePasswordRequest
{
    [JsonPropertyName("CurrentPassword")]
    public string? CurrentPassword { get; set; }

    [JsonPropertyName("NewPassword")]
    public string? NewPassword { get; set; }
}
