using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Payment;

public class CreateScheduleFromPlanRequestValidator : AbstractValidator<CreateScheduleFromPlanRequest>
{
    public CreateScheduleFromPlanRequestValidator()
    {
        RuleFor(request => request.DiscountPercentage!.Value)
            .InclusiveBetween(0, 100)
            .WithMessage("Discount percentage must be between 0 and 100.")
            .When(request => request.DiscountPercentage.HasValue);
    }
}
