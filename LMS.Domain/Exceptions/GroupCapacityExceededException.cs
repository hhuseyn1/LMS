namespace LMS.Domain.Exceptions;

/// <summary>
/// Raised when assigning a student to a group would exceed that group's MaxStudent capacity.
/// Mapped to HTTP 409 Conflict.
/// </summary>
public class GroupCapacityExceededException : Exception
{
    public GroupCapacityExceededException(Guid groupId, int maxStudent)
        : base($"Group '{groupId}' is at full capacity ({maxStudent} student(s)).") { }
}
