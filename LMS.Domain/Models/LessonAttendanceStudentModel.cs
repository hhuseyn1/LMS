using System.Text.Json.Serialization;
using LMS.Domain.Enums;

namespace LMS.Domain.Models;

public class LessonAttendanceStudentModel
{
    [JsonPropertyName("StudentId")]
    public Guid StudentId { get; set; }

    [JsonPropertyName("StudentFullName")]
    public string? StudentFullName { get; set; }

    [JsonPropertyName("Status")]
    public AttendanceStatus? Status { get; set; }

    [JsonPropertyName("Mark")]
    public int? Mark { get; set; }

    [JsonPropertyName("PhotoUrl")]
    public string? PhotoUrl { get; set; }

    [JsonPropertyName("Note")]
    public string? Note { get; set; }

    [JsonPropertyName("IsFrozen")]
    public bool IsFrozen { get; set; }
}

