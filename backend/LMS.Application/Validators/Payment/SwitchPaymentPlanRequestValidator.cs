using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Payment;

public class SwitchPaymentPlanRequestValidator : AbstractValidator<SwitchPaymentPlanRequest>
{
    public SwitchPaymentPlanRequestValidator()
    {
        RuleFor(request => request.NewPaymentPlanTypeId)
            .NotEmpty()
            .WithMessage("A new payment plan type is required.");

        RuleFor(request => request.NewStartDate)
            .NotEqual(default(DateOnly))
            .WithMessage("A start date is required.");

        RuleFor(request => request.Reason)
            .NotEmpty()
            .WithMessage("A reason is required to switch plans.")
            .MaximumLength(500)
            .WithMessage("Reason must be at most 500 characters.");

        RuleFor(request => request.DiscountPercentage!.Value)
            .InclusiveBetween(0, 100)
            .WithMessage("Discount percentage must be between 0 and 100.")
            .When(request => request.DiscountPercentage.HasValue);
    }
}
