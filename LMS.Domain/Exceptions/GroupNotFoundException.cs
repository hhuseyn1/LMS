
namespace LMS.Domain.Exceptions;

public class GroupNotFoundException : Exception
{
    public GroupNotFoundException(Guid groupId) : base($"Group '{groupId}' not found.") { }
    public GroupNotFoundException() : base($"Group 'default' not found.") { }
}