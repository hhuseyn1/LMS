using FluentValidation;
using LMS.Application.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Payment;

public class CheckoutInstallmentsRequestValidator : AbstractValidator<CheckoutInstallmentsRequest>
{
    public CheckoutInstallmentsRequestValidator()
    {
        RuleFor(request => request.InstallmentIds)
            .NotEmpty()
            .WithMessage("Select at least one installment to pay.")
            .Must(ids => ids.Count <= FieldLimits.MaxCheckoutInstallments)
            .WithMessage($"You can pay at most {FieldLimits.MaxCheckoutInstallments} installments at once.");

        RuleForEach(request => request.InstallmentIds)
            .NotEqual(Guid.Empty)
            .WithMessage("Select a valid installment.");
    }
}
