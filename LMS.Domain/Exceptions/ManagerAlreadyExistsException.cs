namespace LMS.Domain.Exceptions;
public class ManagerAlreadyExistsException : AlreadyExistsException
{
    public ManagerAlreadyExistsException(Guid managerId)
        : base($"Manager '{managerId}' already exists.")
    {
    }

    public ManagerAlreadyExistsException(string email)
        : base($"Manager '{email}' already exists.")
    {
    }
}
