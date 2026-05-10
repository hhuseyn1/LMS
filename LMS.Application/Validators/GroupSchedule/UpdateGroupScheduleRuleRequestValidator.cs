using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.GroupSchedule;

public class UpdateGroupScheduleRuleRequestValidator : AbstractValidator<UpdateGroupScheduleRuleRequest>
{
    public UpdateGroupScheduleRuleRequestValidator()
    {
        RuleFor(request => request.DayOfWeek!.Value)
            .IsInEnum()
            .When(request => request.DayOfWeek.HasValue)
            .WithMessage("Select a valid day of week.");

        RuleFor(request => request.Duration!.Value)
            .GreaterThan(TimeSpan.Zero)
            .When(request => request.Duration.HasValue)
            .WithMessage("Duration must be greater than zero.");

        RuleFor(request => request.RoomId!.Value)
            .GreaterThan(0)
            .When(request => request.RoomId.HasValue)
            .WithMessage("Select a room.");

        RuleFor(request => request.MainTeacherId!.Value)
            .NotEqual(Guid.Empty)
            .When(request => request.MainTeacherId.HasValue)
            .WithMessage("Select a primary teacher.");

        RuleFor(request => request.ValidTo!.Value)
            .GreaterThanOrEqualTo(request => request.ValidFrom!.Value)
            .When(request => request.ValidFrom.HasValue && request.ValidTo.HasValue)
            .WithMessage("ValidTo cannot be before ValidFrom.");
    }
}
