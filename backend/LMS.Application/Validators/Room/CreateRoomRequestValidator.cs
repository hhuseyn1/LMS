using LMS.Application.Constants;
using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Room;

public class CreateRoomRequestValidator : AbstractValidator<CreateRoomRequest>
{
    public CreateRoomRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(FieldLimits.RoomName);
    }
}
