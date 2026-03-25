namespace LMS.Domain.Exceptions;
public class UserNotFoundException : Exception
{
    public UserNotFoundException()
        : base($"User not found.")
    {
    }

    public UserNotFoundException(Guid userId)
        : base($"User '{userId}' not found.")
    {
    }

    public UserNotFoundException(string phoneNumber)
        : base($"User '{phoneNumber}' not found.")
    {
    }
}