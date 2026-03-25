namespace LMS.Domain.Exceptions;

public class RoomNotFoundException : Exception
{
    public RoomNotFoundException(int roomId) 
        : base($"Room with id '{roomId}' not found.") {}
}
