namespace LMS.Domain.Exceptions;
public class TeacherAlreadyExistsException(string email)
    : Exception($"Teacher '{email}' already exists.")
{ }