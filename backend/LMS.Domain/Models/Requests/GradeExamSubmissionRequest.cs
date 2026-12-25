using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class GradeExamSubmissionRequest
{
    [JsonPropertyName("Grade")]
    public int Grade { get; set; }

    [JsonPropertyName("TeacherNote")]
    public string? TeacherNote { get; set; }

    /// <summary>The FileVersion of the submission the teacher opened.</summary>
    [JsonPropertyName("FileVersion")]
    public int? FileVersion { get; set; }
}
