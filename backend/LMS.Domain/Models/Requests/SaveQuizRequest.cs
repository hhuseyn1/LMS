using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

/// <summary>Creates a quiz or replaces an existing one's details and questions.</summary>
public class SaveQuizRequest
{
    [JsonPropertyName("Title")] public string? Title { get; set; }
    [JsonPropertyName("Topic")] public string? Topic { get; set; }
    [JsonPropertyName("GroupId")] public Guid GroupId { get; set; }
    [JsonPropertyName("Questions")] public List<SaveQuizQuestionRequest>? Questions { get; set; }
}

public class SaveQuizQuestionRequest
{
    [JsonPropertyName("Text")] public string? Text { get; set; }
    [JsonPropertyName("Options")] public List<string>? Options { get; set; }
    [JsonPropertyName("CorrectOptionIndex")] public int CorrectOptionIndex { get; set; }
    [JsonPropertyName("TimeLimitSeconds")] public int TimeLimitSeconds { get; set; }
}
