namespace LMS.Domain.Exceptions;

public class StudentAlreadyExistsException(string email)
    : AlreadyExistsException($"User '{email}' already exists.")
{ }
