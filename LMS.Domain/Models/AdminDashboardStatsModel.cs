using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class AdminDashboardStatsModel
{
    [JsonPropertyName("TotalStudents")]
    public int TotalStudents { get; set; }

    [JsonPropertyName("TotalTeachers")]
    public int TotalTeachers { get; set; }

    [JsonPropertyName("TotalManagers")]
    public int TotalManagers { get; set; }

    [JsonPropertyName("TotalGroups")]
    public int TotalGroups { get; set; }

    [JsonPropertyName("Monthly")]
    public List<MonthlyDashboardStatsModel> Monthly { get; set; } = new();
}