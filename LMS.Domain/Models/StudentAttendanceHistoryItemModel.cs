using System.Text.Json.Serialization;
using LMS.Domain.Enums;

namespace LMS.Domain.Models;

public class StudentAttendanceHistoryItemModel
{
    [JsonPropertyName("LessonId")]
    public Guid LessonId { get; set; }

    [JsonPropertyName("Date")]
    public DateOnly Date { get; set; }

    [JsonPropertyName("Topic")]
    public string? Topic { get; set; }

    [JsonPropertyName("TeacherFullName")]
    public string? TeacherFullName { get; set; }

    [JsonPropertyName("Status")]
    public AttendanceStatus Status { get; set; }

    [JsonPropertyName("Mark")]
    public int? Mark { get; set; }

    [JsonPropertyName("StartTime")]
    public TimeSpan StartTime { get; set; }

    [JsonPropertyName("Duration")]
    public TimeSpan Duration { get; set; }
}

