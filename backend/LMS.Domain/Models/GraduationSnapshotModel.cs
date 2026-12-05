using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class GraduationSnapshotModel
{
    [JsonPropertyName("StudentId")]
    public Guid StudentId { get; set; }

    [JsonPropertyName("TrackId")]
    public Guid TrackId { get; set; }

    [JsonPropertyName("TrackName")]
    public string? TrackName { get; set; }

    [JsonPropertyName("GraduatedAt")]
    public DateTime GraduatedAt { get; set; }

    [JsonPropertyName("Courses")]
    public GraduationSnapshotCourseModel[] Courses { get; set; } = [];
}
