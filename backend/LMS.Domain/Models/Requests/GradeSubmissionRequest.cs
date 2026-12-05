using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class GradeSubmissionRequest
{
    [JsonPropertyName("Point")]
    public int? Point { get; set; }

    [JsonPropertyName("Note")]
    public string? Note { get; set; } 
}
