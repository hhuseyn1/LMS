using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class UpdateLessonTopicRequest
{
    [JsonPropertyName("Topic")]
    public string? Topic { get; set; }
}

