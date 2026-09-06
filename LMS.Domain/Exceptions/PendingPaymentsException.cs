namespace LMS.Domain.Exceptions;

public class PendingPaymentsException : Exception
{
    public PendingPaymentsException(string message) : base(message) { }
}
