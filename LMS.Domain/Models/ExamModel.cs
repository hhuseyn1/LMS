using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class ExamModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Title")]
    public string? Title { get; set; }

    [JsonPropertyName("GroupId")]
    public Guid GroupId { get; set; }

    [JsonPropertyName("Deadline")]
    public DateTime Deadline { get; set; }

    [JsonPropertyName("HasProjectGuide")]
    public bool HasProjectGuide { get; set; }

    [JsonPropertyName("Created")]
    public DateTime Created { get; set; }

    [JsonPropertyName("IsPastDeadline")]
    public bool IsPastDeadline { get; set; }
}
