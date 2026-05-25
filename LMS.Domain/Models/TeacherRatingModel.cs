using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class TeacherRatingModel
{
    [JsonPropertyName("TeacherId")]
    public Guid TeacherId { get; set; }

    [JsonPropertyName("TeacherName")]
    public string TeacherName { get; set; } = null!;

    [JsonPropertyName("AverageStars")]
    public double AverageStars { get; set; }

    [JsonPropertyName("ReviewCount")]
    public int ReviewCount { get; set; }
}
