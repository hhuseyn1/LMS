using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class LessonModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("GroupId")]
    public Guid GroupId { get; set; }

    [JsonPropertyName("GroupName")]
    public string? GroupName { get; set; }

    [JsonPropertyName("Date")]
    public DateOnly Date { get; set; }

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

    [JsonPropertyName("MainTeacherFullName")]
    public string? MainTeacherFullName { get; set; }

    [JsonPropertyName("SubstituteTeacherId")]
    public Guid? SubstituteTeacherId { get; set; }

    [JsonPropertyName("SubstituteTeacherFullName")]
    public string? SubstituteTeacherFullName { get; set; }

    [JsonPropertyName("IsCancelled")]
    public bool IsCancelled { get; set; }

    [JsonPropertyName("Note")]
    public string? Note { get; set; }

    [JsonPropertyName("Topic")]
    public string? Topic { get; set; }
}