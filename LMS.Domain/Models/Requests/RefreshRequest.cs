using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class RefreshRequest
{
    [JsonPropertyName("AccessToken")]
    public string? AccessToken { get; set; }

    [JsonPropertyName("RefreshToken")]
    public string? RefreshToken { get; set; }
}