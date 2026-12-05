using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Payment;

public class MarkInstallmentPaidRequestValidator : AbstractValidator<MarkInstallmentPaidRequest>
{
    public MarkInstallmentPaidRequestValidator()
    {
        RuleFor(request => request.Note)
            .MaximumLength(500)
            .WithMessage("The note must be at most 500 characters.");
    }
}
