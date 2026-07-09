using System.Text.Json.Serialization;
using LMS.Domain.Enums;

namespace LMS.Domain.Models;

public class StudentTrackEnrollmentModel
{
    [JsonPropertyName("EnrollmentId")]
    public Guid EnrollmentId { get; set; }

    [JsonPropertyName("TrackId")]
    public Guid TrackId { get; set; }

    [JsonPropertyName("TrackName")]
    public string TrackName { get; set; } = null!;

    [JsonPropertyName("EnrolledAt")]
    public DateTime EnrolledAt { get; set; }

    [JsonPropertyName("CompletedAt")]
    public DateTime? CompletedAt { get; set; }

    [JsonPropertyName("AllCoursesCompleted")]
    public bool AllCoursesCompleted { get; set; }

    [JsonPropertyName("Courses")]
    public TrackCourseProgressModel[] Courses { get; set; } = [];
}

public class TrackCourseProgressModel
{
    [JsonPropertyName("CourseId")]
    public Guid CourseId { get; set; }

    [JsonPropertyName("CourseName")]
    public string CourseName { get; set; } = null!;

    [JsonPropertyName("Order")]
    public int Order { get; set; }

    [JsonPropertyName("Status")]
    public CourseProgressStatus Status { get; set; }

    [JsonPropertyName("LatestGrade")]
    public int? LatestGrade { get; set; }

    [JsonPropertyName("IsUnlocked")]
    public bool IsUnlocked { get; set; }
}
