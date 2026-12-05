using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class RoomAvailabilityModel
{
    [JsonPropertyName("RoomId")]
    public int RoomId { get; set; }

    [JsonPropertyName("RoomName")]
    public string? RoomName { get; set; }

    [JsonPropertyName("IsAvailable")]
    public bool IsAvailable { get; set; }

    [JsonPropertyName("ConflictReason")]
    public string? ConflictReason { get; set; }
}
