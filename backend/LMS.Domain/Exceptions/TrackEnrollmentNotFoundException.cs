namespace LMS.Domain.Exceptions;

public class TrackEnrollmentNotFoundException : NotFoundException
{
    public TrackEnrollmentNotFoundException(Guid studentId, Guid trackId)
        : base($"Student '{studentId}' is not enrolled in track '{trackId}'.")
    { }
}
