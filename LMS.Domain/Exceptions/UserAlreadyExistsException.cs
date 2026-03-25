namespace LMS.Domain.Exceptions;
public class UserAlreadyExistsException(string email)
    : Exception($"User '{email}' already exists.")
{ }