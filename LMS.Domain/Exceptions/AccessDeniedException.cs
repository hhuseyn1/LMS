namespace LMS.Domain.Exceptions;

public class AccessDeniedException(Guid userId)
: Exception($"User '{userId}' has insufficient permissions to perform this operation.")
{ }