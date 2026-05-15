using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class UpdateFacultyRequest
{
    [JsonPropertyName("Name")]
    public string? Name { get; set; }
}
