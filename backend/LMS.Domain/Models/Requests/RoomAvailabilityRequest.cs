using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class RoomAvailabilityRequest
{
    [JsonPropertyName("Date")]
    public DateOnly Date { get; set; }

    [JsonPropertyName("StartTime")]
    public TimeSpan StartTime { get; set; }

    [JsonPropertyName("DurationMinutes")]
    public int DurationMinutes { get; set; }
}
