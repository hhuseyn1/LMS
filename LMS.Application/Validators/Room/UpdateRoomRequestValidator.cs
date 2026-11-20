using LMS.Application.Constants;
using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Room;

public class UpdateRoomRequestValidator : AbstractValidator<UpdateRoomRequest>
{
    public UpdateRoomRequestValidator()
    {
        RuleFor(request => request.Name!)
            .NotEmpty()
            .MaximumLength(FieldLimits.RoomName)
            .When(request => request.Name is not null);
    }
}
