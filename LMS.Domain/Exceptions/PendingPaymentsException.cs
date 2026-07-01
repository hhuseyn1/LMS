namespace LMS.Domain.Exceptions;

/// <summary>
/// Raised when a student with outstanding (unpaid) installments is deleted without an
/// explicit Admin/Manager override. Mapped to HTTP 409 Conflict.
/// </summary>
public class PendingPaymentsException : Exception
{
    public PendingPaymentsException(string message) : base(message) { }
}
