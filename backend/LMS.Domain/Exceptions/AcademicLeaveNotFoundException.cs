namespace LMS.Domain.Exceptions;

public class AcademicLeaveNotFoundException(Guid id)
    : NotFoundException($"Academic leave record '{id}' was not found.");
