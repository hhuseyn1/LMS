namespace LMS.Domain.Exceptions;

public class AccountFrozenException()
    : Exception("Your account is frozen because of overdue payments. Please settle your balance or contact the office.")
{ }
