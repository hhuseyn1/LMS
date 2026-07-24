using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class UpdateGroupSettingsRequest
{
    [JsonPropertyName("IsDefault")]
    public bool? IsDefault { get; set; }

    [JsonPropertyName("MaxStudent")]
    public int? MaxStudent { get; set; }

    [JsonPropertyName("FacultyId")]
    public Guid? FacultyId { get; set; }

    // FacultyId omitted (and this false) means "leave unchanged" — Guid? alone can't tell
    // "omitted" apart from "explicitly cleared", so clearing requires this explicit flag.
    [JsonPropertyName("ClearFacultyId")]
    public bool ClearFacultyId { get; set; }

    [JsonPropertyName("CourseId")]
    public Guid? CourseId { get; set; }

    // Same reasoning as ClearFacultyId, for CourseId.
    [JsonPropertyName("ClearCourseId")]
    public bool ClearCourseId { get; set; }
}
