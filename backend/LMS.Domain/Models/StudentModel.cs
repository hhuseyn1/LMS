using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class StudentModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Name")]
    public string? Name { get; set; }

    [JsonPropertyName("Surname")]
    public string? Surname { get; set; }

    [JsonPropertyName("Patronymic")]
    public string? Patronymic { get; set; }

    [JsonPropertyName("Email")]
    public string? Email { get; set; }

    [JsonPropertyName("PhoneNumber")]
    public string? PhoneNumber { get; set; }

    [JsonPropertyName("GroupId")]
    public Guid? GroupId { get; set; }

    [JsonPropertyName("GroupName")]
    public string? GroupName { get; set; }

    [JsonPropertyName("PhotoUrl")]
    public string? PhotoUrl { get; set; }

    [JsonPropertyName("Created")]
    public DateTime Created { get; set; }

    [JsonPropertyName("Disabled")]
    public DateTime? Disabled { get; set; }

    [JsonPropertyName("GraduatedAt")]
    public DateTime? GraduatedAt { get; set; }

    [JsonPropertyName("IsFrozen")]
    public bool IsFrozen { get; set; }

    [JsonPropertyName("IsOnAcademicLeave")]
    public bool IsOnAcademicLeave { get; set; }

    [JsonPropertyName("FacultyBasePrice")]
    public decimal? FacultyBasePrice { get; set; }
}