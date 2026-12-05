using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class TrackModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Name")]
    public string Name { get; set; } = null!;

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("IsActive")]
    public bool IsActive { get; set; }

    [JsonPropertyName("Courses")]
    public TrackCourseItemModel[] Courses { get; set; } = [];

    [JsonPropertyName("Created")]
    public DateTime Created { get; set; }
}

public class TrackCourseItemModel
{
    [JsonPropertyName("CourseId")]
    public Guid CourseId { get; set; }

    [JsonPropertyName("CourseName")]
    public string CourseName { get; set; } = null!;

    [JsonPropertyName("Order")]
    public int Order { get; set; }
}
