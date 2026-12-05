using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class CreateFacultyRequest
{
    [JsonPropertyName("Name")]
    public string? Name { get; set; }
}
