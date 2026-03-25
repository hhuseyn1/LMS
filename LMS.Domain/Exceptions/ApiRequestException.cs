namespace LMS.Domain.Exceptions;

public class ApiRequestException(string? message)
    : Exception(message ?? "Request failed.")
{ }