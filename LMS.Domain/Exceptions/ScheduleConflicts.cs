namespace LMS.Domain.Exceptions;

public class TeacherScheduleConflictException : ScheduleConflictException
{
    public TeacherScheduleConflictException(Guid teacherId)
        : base($"Teacher '{teacherId}' has a schedule conflict") { }
}

public class RoomScheduleConflictException : ScheduleConflictException
{
    public RoomScheduleConflictException(int roomId)
        : base($"Room '{roomId}' has a schedule conflict") { }
}

public class GroupScheduleConflictException : ScheduleConflictException
{
    public GroupScheduleConflictException(Guid groupId)
        : base($"Group '{groupId}' has a schedule conflict") { }
}
