namespace LMS.Domain.Exceptions;

public class GroupCapacityExceededException : Exception
{
    public GroupCapacityExceededException(Guid groupId, int maxStudent)
        : base($"Group '{groupId}' is at full capacity ({maxStudent} student(s)).") { }
}
