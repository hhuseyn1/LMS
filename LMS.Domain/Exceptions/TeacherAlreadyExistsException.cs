namespace LMS.Domain.Exceptions;

public class TeacherAlreadyExistsException(string email)
    : AlreadyExistsException($"Teacher '{email}' already exists.")
{ }
