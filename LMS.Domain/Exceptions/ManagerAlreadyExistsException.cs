namespace LMS.Domain.Exceptions;
public class ManagerAlreadyExistsException : Exception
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