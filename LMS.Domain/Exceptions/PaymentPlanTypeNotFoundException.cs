namespace LMS.Domain.Exceptions;

public class PaymentPlanTypeNotFoundException : NotFoundException
{
    public PaymentPlanTypeNotFoundException(Guid id)
        : base($"Payment plan type '{id}' not found.")
    {
    }
}
