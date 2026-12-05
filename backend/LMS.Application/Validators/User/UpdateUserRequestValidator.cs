using LMS.Application.Constants;
using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.User;

public class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(request => request.Name!)
            .NotEmpty()
            .MaximumLength(FieldLimits.PersonName)
            .When(request => request.Name is not null);

        RuleFor(request => request.Surname!)
            .NotEmpty()
            .MaximumLength(FieldLimits.PersonName)
            .When(request => request.Surname is not null);

        RuleFor(request => request.Patronymic!)
            .MaximumLength(FieldLimits.PersonName)
            .When(request => !string.IsNullOrWhiteSpace(request.Patronymic));

        RuleFor(request => request.PhoneNumber!)
            .MaximumLength(FieldLimits.PhoneNumber)
            .When(request => !string.IsNullOrWhiteSpace(request.PhoneNumber));
    }
}
