namespace LMS.Domain.Enums;

/// <summary>
/// Derived progress of a single course within a track for a given student.
/// Never persisted — computed from the student's latest graded exam submission.
/// </summary>
public enum CourseProgressStatus
{
    NotStarted = 0,
    InProgress = 1,
    Completed = 2,
    Failed = 3
}
