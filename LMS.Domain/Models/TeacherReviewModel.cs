using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class TeacherReviewModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("TeacherName")]
    public string TeacherName { get; set; } = null!;

    [JsonPropertyName("Stars")]
    public int Stars { get; set; }

    [JsonPropertyName("Comment")]
    public string? Comment { get; set; }

    [JsonPropertyName("CreatedAt")]
    public DateTime CreatedAt { get; set; }
}
