namespace LMS.Domain.Exceptions;
public class ManagerNotFoundException : NotFoundException
{
    public ManagerNotFoundException(Guid managerId)
        : base($"Manager '{managerId}' not found.")
    {
    }
}
