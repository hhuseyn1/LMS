namespace LMS.Domain.Exceptions;

public class SessionNotFoundException(Guid sessionId)
    : Exception($"Session '{sessionId}' not found.")
{ }