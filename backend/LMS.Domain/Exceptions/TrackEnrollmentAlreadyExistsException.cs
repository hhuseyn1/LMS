namespace LMS.Domain.Exceptions;

public class TrackEnrollmentAlreadyExistsException : AlreadyExistsException
{
    public TrackEnrollmentAlreadyExistsException(Guid studentId, Guid trackId)
        : base($"Student '{studentId}' is already enrolled in track '{trackId}'.")
    { }
}
