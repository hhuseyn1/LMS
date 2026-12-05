using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class SubmitTeacherReviewRequest
{
    [JsonPropertyName("LessonId")]
    public Guid LessonId { get; set; }

    [JsonPropertyName("TeacherId")]
    public Guid TeacherId { get; set; }

    [JsonPropertyName("Stars")]
    public int Stars { get; set; }

    [JsonPropertyName("Comment")]
    public string? Comment { get; set; }
}
