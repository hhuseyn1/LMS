using LMS.Application.Constants;
using FluentValidation;
using LMS.Domain.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Teacher;

public class UpdateTeacherRequestValidator : AbstractValidator<UpdateTeacherRequest>
{
    public UpdateTeacherRequestValidator()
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
            .Matches(ValidationConstants.AzerbaijaniMobilePhone)
            .WithMessage(ValidationConstants.AzerbaijaniMobilePhoneMessage)
            .When(request => !string.IsNullOrWhiteSpace(request.PhoneNumber));
    }
}
