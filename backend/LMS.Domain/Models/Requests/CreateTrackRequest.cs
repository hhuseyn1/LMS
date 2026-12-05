using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class CreateTrackRequest
{
    [JsonPropertyName("Name")]
    public string? Name { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("CourseIds")]
    public Guid[] CourseIds { get; set; } = [];
}
