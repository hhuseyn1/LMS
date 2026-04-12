namespace LMS.Domain.Exceptions;

public class ForbiddenException()
    : Exception("You do not have permission to perform this operation.")
{ }
