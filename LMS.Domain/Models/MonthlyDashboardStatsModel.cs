using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class MonthlyDashboardStatsModel
{
    [JsonPropertyName("Year")]
    public int Year { get; set; }

    [JsonPropertyName("Month")]
    public int Month { get; set; }

    [JsonPropertyName("NewStudents")]
    public int NewStudents { get; set; }

    [JsonPropertyName("NewTeachers")]
    public int NewTeachers { get; set; }

    [JsonPropertyName("NewManagers")]
    public int NewManagers { get; set; }

    [JsonPropertyName("NewGroups")]
    public int NewGroups { get; set; }
}