namespace LMS.Domain.Exceptions;

/// <summary>
/// Raised when an operation targets an email that belongs to a soft-deleted student.
/// The caller should reactivate the existing record instead of creating a new one.
/// Mapped to HTTP 410 Gone so clients can distinguish it from a plain conflict.
/// </summary>
public class StudentDeletedException : Exception
{
    public StudentDeletedException(string message) : base(message) { }
}
