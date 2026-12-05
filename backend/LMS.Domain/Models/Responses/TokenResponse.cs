using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Responses;
public class TokenResponse
{
    [JsonPropertyName("AccessToken")]
    public string? AccessToken { get; set; }

    [JsonPropertyName("RefreshToken")]
    public string? RefreshToken { get; set; }

    [JsonPropertyName("AccessTokenExpires")]
    public DateTime? AccessTokenExpires { get; set; }

    [JsonPropertyName("RefreshTokenExpires")]
    public DateTime? RefreshTokenExpires { get; set; }
}