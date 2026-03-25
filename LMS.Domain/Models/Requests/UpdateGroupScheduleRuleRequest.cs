using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class UpdateGroupScheduleRuleRequest
{
    [JsonPropertyName("DayOfWeek")]
    public DayOfWeek? DayOfWeek { get; set; }

    [JsonPropertyName("StartTime")]
    public TimeSpan? StartTime { get; set; }

    [JsonPropertyName("Duration")]
    public TimeSpan? Duration { get; set; }

    [JsonPropertyName("RoomId")]
    public int? RoomId { get; set; }

    [JsonPropertyName("MainTeacherId")]
    public Guid? MainTeacherId { get; set; }

    [JsonPropertyName("ValidFrom")]
    public DateOnly? ValidFrom { get; set; }

    [JsonPropertyName("ValidTo")]
    public DateOnly? ValidTo { get; set; }
}