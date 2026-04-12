using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class TeacherLessonCardModel
{
    [JsonPropertyName("LessonId")]
    public Guid LessonId { get; set; }

    [JsonPropertyName("GroupId")]
    public Guid GroupId { get; set; }

    [JsonPropertyName("GroupName")]
    public string? GroupName { get; set; }

    [JsonPropertyName("StartTime")]
    public TimeSpan StartTime { get; set; }

    [JsonPropertyName("EndTime")]
    public TimeSpan EndTime { get; set; }

    [JsonPropertyName("RoomName")]
    public string? RoomName { get; set; }

    [JsonPropertyName("MainTeacherFullName")]
    public string? MainTeacherFullName { get; set; }

    [JsonPropertyName("SubstituteTeacherId")]
    public Guid? SubstituteTeacherId { get; set; }

    [JsonPropertyName("SubstituteTeacherFullName")]
    public string? SubstituteTeacherFullName { get; set; }

    [JsonPropertyName("Topic")]
    public string? Topic { get; set; }
}

