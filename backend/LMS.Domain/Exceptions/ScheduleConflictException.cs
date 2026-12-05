namespace LMS.Domain.Exceptions;

public abstract class ScheduleConflictException(string message) : Exception(message);
