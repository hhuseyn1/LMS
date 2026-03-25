using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class GradeHomeworkRequest
{
    [JsonPropertyName("SubmissionId")]
    public Guid SubmissionId { get; set; }

    [JsonPropertyName("Point")]
    public int? Point { get; set; }
}