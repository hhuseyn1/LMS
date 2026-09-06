using LMS.Domain.Models;

namespace LMS.Application.Interfaces;

public interface ITrackEnrollmentService
{
    Task EnrollAsync(Guid studentId, Guid trackId);
    Task UnenrollAsync(Guid studentId, Guid trackId);
    Task<StudentTrackEnrollmentModel[]> GetStudentTracksAsync(Guid studentId);

    Task EvaluateTrackCompletionAsync(Guid studentId, Guid trackId, CancellationToken cancellationToken = default);

    Task EvaluateGroupCompletionAsync(Guid studentId, Guid groupId, CancellationToken cancellationToken = default);

    Task CreateGraduationSnapshotAsync(Guid studentId, Guid? trackId = null, CancellationToken cancellationToken = default);
}
