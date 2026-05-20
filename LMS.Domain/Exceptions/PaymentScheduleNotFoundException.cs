namespace LMS.Domain.Exceptions;

public class PaymentScheduleNotFoundException : NotFoundException
{
    public PaymentScheduleNotFoundException(Guid scheduleId)
        : base($"Payment schedule '{scheduleId}' not found.")
    {
    }
}
