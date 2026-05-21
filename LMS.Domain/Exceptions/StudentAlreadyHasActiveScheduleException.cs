namespace LMS.Domain.Exceptions;

public class StudentAlreadyHasActiveScheduleException(Guid studentId)
    : Exception($"Student {studentId} already has an active payment schedule with unpaid installments.");
