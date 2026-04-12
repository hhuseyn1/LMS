using System.Text.Json.Serialization;
using LMS.Domain.Enums;

namespace LMS.Domain.Models.Requests;

public class UpdateStudentAttendanceRequest
{
    [JsonPropertyName("Status")]
    public AttendanceStatus Status { get; set; }

    [JsonPropertyName("Mark")]
    public int? Mark { get; set; }

    [JsonPropertyName("IsConductedBySubstitute")]
    public bool IsConductedBySubstitute { get; set; }
}

