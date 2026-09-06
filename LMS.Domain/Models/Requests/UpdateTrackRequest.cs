using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class UpdateTrackRequest
{
    [JsonPropertyName("Name")]
    public string? Name { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("IsActive")]
    public bool? IsActive { get; set; }

    [JsonPropertyName("CourseIds")]
    public Guid[] CourseIds { get; set; } = [];
}
