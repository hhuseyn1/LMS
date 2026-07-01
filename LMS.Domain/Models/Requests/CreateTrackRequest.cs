using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class CreateTrackRequest
{
    [JsonPropertyName("Name")]
    public string? Name { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    // Ordered course ids defining the track sequence; order = array position.
    [JsonPropertyName("CourseIds")]
    public Guid[] CourseIds { get; set; } = [];
}
