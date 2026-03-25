namespace LMS.Domain.Exceptions;
public class ManagerNotFoundException : Exception
{
    public ManagerNotFoundException(Guid managerId)
        : base($"Manager '{managerId}' not found.")
    {
    }
}