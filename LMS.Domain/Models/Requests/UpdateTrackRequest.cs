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

    // Ordered course ids; replaces the track's course sequence wholesale. Order = array position.
    [JsonPropertyName("CourseIds")]
    public Guid[] CourseIds { get; set; } = [];
}
