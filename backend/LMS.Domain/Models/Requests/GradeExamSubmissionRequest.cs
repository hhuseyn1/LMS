using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class GradeExamSubmissionRequest
{
    [JsonPropertyName("Grade")]
    public int Grade { get; set; }

    [JsonPropertyName("TeacherNote")]
    public string? TeacherNote { get; set; }
}
