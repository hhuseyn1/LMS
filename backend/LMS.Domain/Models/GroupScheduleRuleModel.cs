using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class GroupScheduleRuleModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("GroupId")]
    public Guid GroupId { get; set; }

    [JsonPropertyName("DayOfWeek")]
    public DayOfWeek DayOfWeek { get; set; }

    [JsonPropertyName("StartTime")]
    public TimeSpan StartTime { get; set; }

    [JsonPropertyName("Duration")]
    public TimeSpan Duration { get; set; }

    [JsonPropertyName("RoomId")]
    public int RoomId { get; set; }

    [JsonPropertyName("RoomName")]
    public string? RoomName { get; set; }

    [JsonPropertyName("MainTeacherId")]
    public Guid MainTeacherId { get; set; }

    [JsonPropertyName("MainTeacherName")]
    public string? MainTeacherName { get; set; }

    [JsonPropertyName("ValidFrom")]
    public DateOnly ValidFrom { get; set; }

    [JsonPropertyName("ValidTo")]
    public DateOnly ValidTo { get; set; }
}