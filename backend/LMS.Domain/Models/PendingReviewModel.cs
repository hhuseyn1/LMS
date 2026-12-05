using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class PendingReviewModel
{
    [JsonPropertyName("LessonId")]
    public Guid LessonId { get; set; }

    [JsonPropertyName("TeacherId")]
    public Guid TeacherId { get; set; }

    [JsonPropertyName("TeacherName")]
    public string TeacherName { get; set; } = null!;

    [JsonPropertyName("Date")]
    public DateOnly Date { get; set; }

    [JsonPropertyName("StartTime")]
    public TimeSpan StartTime { get; set; }

    [JsonPropertyName("Duration")]
    public TimeSpan Duration { get; set; }
}
