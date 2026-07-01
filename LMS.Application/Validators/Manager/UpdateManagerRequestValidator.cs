using FluentValidation;
using LMS.Domain.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Manager;

public class UpdateManagerRequestValidator : AbstractValidator<UpdateManagerRequest>
{
    public UpdateManagerRequestValidator()
    {
        RuleFor(request => request.Name!)
            .NotEmpty()
            .When(request => request.Name is not null);

        RuleFor(request => request.Surname!)
            .NotEmpty()
            .When(request => request.Surname is not null);

        RuleFor(request => request.Patronymic!)
            .MaximumLength(200)
            .When(request => !string.IsNullOrWhiteSpace(request.Patronymic));

        RuleFor(request => request.PhoneNumber!)
            .MaximumLength(50)
            .Matches(ValidationConstants.AzerbaijaniMobilePhone)
            .WithMessage(ValidationConstants.AzerbaijaniMobilePhoneMessage)
            .When(request => !string.IsNullOrWhiteSpace(request.PhoneNumber));
    }
}
