using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators;

public class UpdateRoomRequestValidator : AbstractValidator<UpdateRoomRequest>
{
    public UpdateRoomRequestValidator()
    {
        RuleFor(request => request.Name!)
            .NotEmpty()
            .When(request => request.Name is not null);
    }
}
