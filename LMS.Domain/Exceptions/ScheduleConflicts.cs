namespace LMS.Domain.Exceptions;

public class TeacherScheduleConflictException : Exception
{
    public TeacherScheduleConflictException(Guid teacherId)
        : base($"Teacher '{teacherId}' has a schedule conflict") { }
}

public class RoomScheduleConflictException : Exception
{
    public RoomScheduleConflictException(int roomId)
        : base($"Room '{roomId}' has a schedule conflict") { }
}

public class GroupScheduleConflictException : Exception
{
    public GroupScheduleConflictException(Guid groupId)
        : base($"Group '{groupId}' has a schedule conflict") { }
}