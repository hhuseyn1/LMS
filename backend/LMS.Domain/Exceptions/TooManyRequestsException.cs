namespace LMS.Domain.Exceptions;

public class TooManyRequestsException() : Exception("Too many failed attempts. Please try again in 15 minutes.");
