namespace LMS.Domain.Exceptions;

public class TeacherAlreadyExistsException(string email)
    : AlreadyExistsException($"User '{email}' already exists.")
{ }
