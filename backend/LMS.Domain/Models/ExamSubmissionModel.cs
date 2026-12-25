using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class ExamSubmissionModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("ExamId")]
    public Guid ExamId { get; set; }

    [JsonPropertyName("StudentId")]
    public Guid StudentId { get; set; }

    [JsonPropertyName("AttemptNumber")]
    public int AttemptNumber { get; set; }

    [JsonPropertyName("FileVersion")]
    public int FileVersion { get; set; }

    [JsonPropertyName("StudentFullName")]
    public string? StudentFullName { get; set; }

    [JsonPropertyName("SubmittedAt")]
    public DateTime SubmittedAt { get; set; }

    [JsonPropertyName("Grade")]
    public int? Grade { get; set; }

    [JsonPropertyName("TeacherNote")]
    public string? TeacherNote { get; set; }

    [JsonPropertyName("GradedAt")]
    public DateTime? GradedAt { get; set; }
}
