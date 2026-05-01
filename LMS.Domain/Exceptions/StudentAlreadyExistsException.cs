namespace LMS.Domain.Exceptions;

public class StudentAlreadyExistsException(string email)
    : AlreadyExistsException($"Student '{email}' already exists.")
{ }
