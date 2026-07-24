using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Payment;

public class CreatePaymentPlanTypeRequestValidator : AbstractValidator<CreatePaymentPlanTypeRequest>
{
    public CreatePaymentPlanTypeRequestValidator()
    {
        RuleFor(request => request.DiscountPercentage)
            .InclusiveBetween(0, 100)
            .WithMessage("Discount percentage must be between 0 and 100.");
    }
}
