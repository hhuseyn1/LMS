using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Payment;

public class UpdatePaymentPlanTypeRequestValidator : AbstractValidator<UpdatePaymentPlanTypeRequest>
{
    public UpdatePaymentPlanTypeRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(request => request.IntervalMonths)
            .InclusiveBetween(1, 12)
            .WithMessage("The payment interval must be between 1 and 12 months.");

        RuleFor(request => request.TotalDurationMonths)
            .InclusiveBetween(1, 120)
            .WithMessage("The total duration must be between 1 and 120 months.");

        RuleFor(request => request.DiscountPercentage)
            .InclusiveBetween(0, 100)
            .WithMessage("Discount percentage must be between 0 and 100.");

        RuleFor(request => request.Description!)
            .MaximumLength(500)
            .When(request => request.Description is not null);
    }
}
