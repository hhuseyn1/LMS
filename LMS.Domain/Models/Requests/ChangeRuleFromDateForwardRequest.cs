using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class ChangeRuleFromDateForwardRequest
{
    [JsonPropertyName("EffectiveFrom")]
    public DateOnly EffectiveFrom { get; set; }

    [JsonPropertyName("StartTime")]
    public TimeSpan? StartTime { get; set; }

    [JsonPropertyName("Duration")]
    public TimeSpan? Duration { get; set; }

    [JsonPropertyName("RoomId")]
    public int RoomId { get; set; }

    [JsonPropertyName("MainTeacherId")]
    public Guid? MainTeacherId { get; set; }
}