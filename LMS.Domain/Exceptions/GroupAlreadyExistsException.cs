namespace LMS.Domain.Exceptions;
public class GroupAlreadyExistsException(string name)
    : Exception($"Group '{name}' already exists.")
{ }