using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Room;

public class RoomAvailabilityRequestValidator : AbstractValidator<RoomAvailabilityRequest>
{
    public RoomAvailabilityRequestValidator()
    {
        RuleFor(request => request.Date).NotEmpty();

        RuleFor(request => request.StartTime)
            .GreaterThanOrEqualTo(TimeSpan.Zero)
            .LessThan(TimeSpan.FromDays(1));

        RuleFor(request => request.DurationMinutes)
            .GreaterThan(0)
            .LessThanOrEqualTo(8 * 60);
    }
}
