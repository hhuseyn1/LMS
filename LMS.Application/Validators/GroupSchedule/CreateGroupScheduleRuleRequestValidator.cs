using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.GroupSchedule;

public class CreateGroupScheduleRuleRequestValidator : AbstractValidator<CreateGroupScheduleRuleRequest>
{
    public CreateGroupScheduleRuleRequestValidator()
    {
        RuleFor(request => request.DayOfWeek).IsInEnum().WithMessage("Select a valid day of week.");

        RuleFor(request => request.MainTeacherId).NotEqual(Guid.Empty);
        RuleFor(request => request.RoomId).GreaterThan(0);
        RuleFor(request => request.Duration).GreaterThan(TimeSpan.Zero);
        RuleFor(request => request.ValidTo).NotEqual(default(DateOnly));
        RuleFor(request => request.ValidTo)
            .GreaterThanOrEqualTo(request => request.ValidFrom)
            .WithMessage("ValidTo must be greater than or equal to ValidFrom.");
    }
}
