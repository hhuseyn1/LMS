namespace LMS.Domain.Exceptions;

public class SessionNotFoundException(Guid sessionId)
    : NotFoundException($"Session '{sessionId}' not found.")
{ }
