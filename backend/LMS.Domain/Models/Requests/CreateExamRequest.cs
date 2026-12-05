using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class CreateExamRequest
{
    [JsonPropertyName("Title")]
    public string? Title { get; set; }

    [JsonPropertyName("GroupId")]
    public Guid GroupId { get; set; }

    [JsonPropertyName("Deadline")]
    public DateTime Deadline { get; set; }
}
