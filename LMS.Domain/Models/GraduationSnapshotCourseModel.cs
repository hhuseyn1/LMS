using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class GraduationSnapshotCourseModel
{
    [JsonPropertyName("CourseId")]
    public Guid CourseId { get; set; }

    [JsonPropertyName("CourseName")]
    public string CourseName { get; set; } = null!;

    [JsonPropertyName("Grade")]
    public int Grade { get; set; }

    [JsonPropertyName("GradedAt")]
    public DateTime GradedAt { get; set; }
}
