using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class StudentRankingModel
{
    [JsonPropertyName("StudentId")]
    public Guid StudentId { get; set; }

    [JsonPropertyName("FullName")]
    public string FullName { get; set; } = null!;

    [JsonPropertyName("Patronymic")]
    public string? Patronymic { get; set; }

    [JsonPropertyName("PhotoUrl")]
    public string? PhotoUrl { get; set; }

    [JsonPropertyName("TotalPoints")]
    public int TotalPoints { get; set; }

    [JsonPropertyName("Rank")]
    public int Rank { get; set; }

    [JsonPropertyName("GradeCategory")]
    public string GradeCategory { get; set; } = null!;
}
