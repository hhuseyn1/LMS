namespace LMS.Domain.Exceptions;

public class RoomNotFoundException : NotFoundException
{
    public RoomNotFoundException(int roomId)
        : base($"Room with id '{roomId}' not found.") { }
}
