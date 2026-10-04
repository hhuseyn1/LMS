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

        RuleFor(request => request.BaseCoursePrice!.Value)
            .GreaterThan(0)
            .LessThanOrEqualTo(CreatePaymentScheduleRequestValidator.MaxAmount)
            .Must(price => decimal.Round(price, 2) == price)
            .WithMessage("The base price must be between 0.01 and 1,000,000 with at most 2 decimal places.")
            .When(request => request.BaseCoursePrice.HasValue);

        RuleFor(request => request.OverrideDurationMonths!.Value)
            .InclusiveBetween(1, 120)
            .WithMessage("The duration must be between 1 and 120 months.")
            .When(request => request.OverrideDurationMonths.HasValue);

        RuleFor(request => request.StartDate)
            .Must(date => date >= new DateOnly(2000, 1, 1) && date <= DateOnly.FromDateTime(DateTime.UtcNow).AddYears(10))
            .WithMessage("The start date must be within the next 10 years.");

        RuleFor(request => request.Description!)
            .MaximumLength(500)
            .When(request => request.Description is not null);
    }
}
