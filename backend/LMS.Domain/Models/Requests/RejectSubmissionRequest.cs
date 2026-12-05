using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class RejectSubmissionRequest
{
    [JsonPropertyName("Reason")]
    public string? Reason { get; set; }
}
