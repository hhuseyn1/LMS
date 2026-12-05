namespace LMS.Domain.Exceptions;

public class GroupAlreadyExistsException(string name)
    : AlreadyExistsException($"Group '{name}' already exists.")
{ }
