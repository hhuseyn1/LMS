using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class GrantAcademicLeaveRequest
{
    [JsonPropertyName("StartDate")]
    public DateOnly StartDate { get; set; }

    [JsonPropertyName("EndDate")]
    public DateOnly? EndDate { get; set; }

    [JsonPropertyName("Reason")]
    public string? Reason { get; set; }
}
