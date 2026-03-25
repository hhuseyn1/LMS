namespace LMS.Domain.Exceptions;

public class StudentAlreadyExistsException(string email)
    : Exception($"Student '{email}' already exists.")
{ }