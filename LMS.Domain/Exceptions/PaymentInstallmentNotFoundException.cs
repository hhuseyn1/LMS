namespace LMS.Domain.Exceptions;

public class PaymentInstallmentNotFoundException : NotFoundException
{
    public PaymentInstallmentNotFoundException(Guid installmentId)
        : base($"Payment installment '{installmentId}' not found.")
    {
    }
}
