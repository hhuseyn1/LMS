using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class CreateStudentCommentRequest
{
    [JsonPropertyName("Content")]
    public string Content { get; set; } = null!;
}
