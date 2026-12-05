namespace LMS.Domain.Exceptions;

public class TrackNotFoundException : NotFoundException
{
    public TrackNotFoundException()
        : base("Track not found.")
    { }

    public TrackNotFoundException(Guid trackId)
        : base($"Track '{trackId}' not found.")
    { }
}
