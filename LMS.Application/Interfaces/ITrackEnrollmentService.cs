using LMS.Domain.Models;

namespace LMS.Application.Interfaces;

public interface ITrackEnrollmentService
{
    Task EnrollAsync(Guid studentId, Guid trackId);
    Task UnenrollAsync(Guid studentId, Guid trackId);
    Task<StudentTrackEnrollmentModel[]> GetStudentTracksAsync(Guid studentId);

    /// <summary>
    /// Evaluates a single track enrollment: if every course is completed and it is not
    /// already marked complete, stamps CompletedAt and attempts student-wide graduation
    /// through the existing graduation guards (never throws on a blocked guard).
    /// </summary>
    Task EvaluateTrackCompletionAsync(Guid studentId, Guid trackId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Grading hook: resolves the course a group maps to and re-evaluates completion for
    /// every not-yet-completed track enrollment of the student that contains that course.
    /// </summary>
    Task EvaluateGroupCompletionAsync(Guid studentId, Guid groupId, CancellationToken cancellationToken = default);
}
