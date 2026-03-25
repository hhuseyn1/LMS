using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class UpdateRoomRequest
{
    [JsonPropertyName("Name")]
    public string? Name { get; set; }

    [JsonPropertyName("IsAvailable")]
    public bool? IsAvailable { get; set; }
}