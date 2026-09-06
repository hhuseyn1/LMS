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

    [JsonPropertyName("ClearFacultyId")]
    public bool ClearFacultyId { get; set; }

    [JsonPropertyName("CourseId")]
    public Guid? CourseId { get; set; }

    [JsonPropertyName("ClearCourseId")]
    public bool ClearCourseId { get; set; }
}
