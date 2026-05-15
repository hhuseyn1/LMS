using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class MyRankingModel
{
    [JsonPropertyName("TotalPoints")]
    public int TotalPoints { get; set; }

    [JsonPropertyName("GroupRank")]
    public int GroupRank { get; set; }

    [JsonPropertyName("GroupSize")]
    public int GroupSize { get; set; }

    [JsonPropertyName("FacultyRank")]
    public int? FacultyRank { get; set; }

    [JsonPropertyName("FacultySize")]
    public int? FacultySize { get; set; }

    [JsonPropertyName("FacultyName")]
    public string? FacultyName { get; set; }

    [JsonPropertyName("GradeCategory")]
    public string GradeCategory { get; set; } = null!;
}
