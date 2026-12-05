using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class CreateCourseRequest
{
    [JsonPropertyName("Name")]
    public string? Name { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }
}
