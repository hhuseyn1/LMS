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

    /// <summary>
    /// Immutable audit stamp: when this enrollment first reached full completion (all courses
    /// passed). Set once and never cleared — a later regrade-below-pass or submission reset does
    /// not revoke it, mirroring one-way graduation. Independent of <see cref="AllCoursesCompleted"/>.
    /// </summary>
    [JsonPropertyName("CompletedAt")]
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Live derived snapshot: whether every course is currently passing, recomputed on each read
    /// from the latest exam results. May be false while <see cref="CompletedAt"/> is set (e.g. a
    /// grade was corrected downward after completion) — the two fields are intentionally independent.
    /// </summary>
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
