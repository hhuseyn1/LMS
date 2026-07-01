using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class GroupModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Name")]
    public string? Name { get; set; } 

    [JsonPropertyName("Students")]
    public List<StudentModel> Students { get; set; } = [];

    [JsonPropertyName("Teachers")]
    public List<TeacherModel> Teachers { get; set; } = [];

    [JsonPropertyName("IsDefault")]
    public bool IsDefault { get; set; }

    [JsonPropertyName("MaxStudent")]
    public int MaxStudent { get; set; }

    [JsonPropertyName("FacultyId")]
    public Guid? FacultyId { get; set; }

    [JsonPropertyName("FacultyName")]
    public string? FacultyName { get; set; }

    [JsonPropertyName("CourseId")]
    public Guid? CourseId { get; set; }

    [JsonPropertyName("CourseName")]
    public string? CourseName { get; set; }
}