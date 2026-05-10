using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.GroupSchedule;

public class ChangeRuleFromDateForwardRequestValidator : AbstractValidator<ChangeRuleFromDateForwardRequest>
{
    public ChangeRuleFromDateForwardRequestValidator()
    {
        RuleFor(request => request.RoomId).GreaterThan(0).WithMessage("Select a room.");

        RuleFor(request => request.Duration!.Value)
            .GreaterThan(TimeSpan.Zero)
            .When(request => request.Duration.HasValue)
            .WithMessage("Duration must be greater than zero.");

        RuleFor(request => request.MainTeacherId!.Value)
            .NotEqual(Guid.Empty)
            .When(request => request.MainTeacherId.HasValue)
            .WithMessage("Select a primary teacher.");
    }
}
