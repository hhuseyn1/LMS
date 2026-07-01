namespace LMS.Domain.Exceptions;

/// <summary>
/// Raised when a frozen student attempts an action they are locked out of (e.g. login).
/// Mapped to HTTP 403 Forbidden so the client can show the explanatory message.
/// </summary>
public class AccountFrozenException()
    : Exception("Your account is frozen because of overdue payments. Please settle your balance or contact the office.")
{ }
