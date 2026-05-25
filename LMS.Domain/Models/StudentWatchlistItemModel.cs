using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class StudentWatchlistItemModel
{
    [JsonPropertyName("StudentId")]
    public Guid StudentId { get; set; }

    [JsonPropertyName("FullName")]
    public string FullName { get; set; } = null!;

    [JsonPropertyName("Patronymic")]
    public string? Patronymic { get; set; }

    [JsonPropertyName("GroupId")]
    public Guid? GroupId { get; set; }

    [JsonPropertyName("GroupName")]
    public string? GroupName { get; set; }

    [JsonPropertyName("TotalPoints")]
    public int TotalPoints { get; set; }

    [JsonPropertyName("GradeCategory")]
    public string GradeCategory { get; set; } = null!;

    [JsonPropertyName("AbsenceCount")]
    public int AbsenceCount { get; set; }

    [JsonPropertyName("TotalLessons")]
    public int TotalLessons { get; set; }

    [JsonPropertyName("MissingHomeworkCount")]
    public int MissingHomeworkCount { get; set; }

    [JsonPropertyName("ConsecutiveAbsences")]
    public int ConsecutiveAbsences { get; set; }

    [JsonPropertyName("AverageGrade")]
    public double AverageGrade { get; set; }
}
