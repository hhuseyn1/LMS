using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class StudentCommentModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("StudentId")]
    public Guid StudentId { get; set; }

    [JsonPropertyName("TeacherId")]
    public Guid TeacherId { get; set; }

    [JsonPropertyName("TeacherFullName")]
    public string TeacherFullName { get; set; } = null!;

    [JsonPropertyName("Content")]
    public string Content { get; set; } = null!;

    [JsonPropertyName("CreatedAt")]
    public DateTime CreatedAt { get; set; }
}
