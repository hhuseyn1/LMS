using Microsoft.AspNetCore.Http;
using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class UpdateHomeworkRequest
{
    [JsonPropertyName("Title")]
    public string? Title { get; set; }

    [JsonPropertyName("Comment")]
    public string? Comment { get; set; }

    [JsonPropertyName("Deadline")]
    public DateTime? Deadline { get; set; }

    [JsonPropertyName("LessonId")]
    public Guid? LessonId { get; set; }

    [JsonPropertyName("File")]
    public IFormFile? File { get; set; }
}
