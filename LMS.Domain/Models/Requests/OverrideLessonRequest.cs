using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class OverrideLessonRequest
{
    [JsonPropertyName("LessonId")]
    public Guid? LessonId { get; set; }      

    [JsonPropertyName("GroupId")]
    public Guid GroupId { get; set; }

    [JsonPropertyName("Date")]
    public DateOnly Date { get; set; }

    [JsonPropertyName("StartTime")]
    public TimeSpan StartTime { get; set; }

    [JsonPropertyName("Duration")]
    public TimeSpan Duration { get; set; }

    [JsonPropertyName("RoomId")]
    public int RoomId { get; set; }

    [JsonPropertyName("MainTeacherId")]
    public Guid MainTeacherId { get; set; }

    [JsonPropertyName("SubstituteTeacherId")]
    public Guid? SubstituteTeacherId { get; set; }

    [JsonPropertyName("IsCancelled")]
    public bool IsCancelled { get; set; }

    [JsonPropertyName("Note")]
    public string? Note { get; set; }
}