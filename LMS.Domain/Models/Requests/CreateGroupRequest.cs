using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class CreateGroupRequest
{
    [JsonPropertyName("Name")]
    public string? Name { get; set; } 

    [JsonPropertyName("StudentIds")]
    public List<Guid>? StudentIds { get; set; } = [];

    [JsonPropertyName("FacultyId")]
    public Guid? FacultyId { get; set; }
}