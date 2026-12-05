using LMS.Application.Constants;
using FluentValidation;
using LMS.Domain.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Teacher;

public class UpdateTeacherProfileRequestValidator : AbstractValidator<UpdateTeacherProfileRequest>
{
    public UpdateTeacherProfileRequestValidator()
    {
        RuleFor(request => request.Patronymic)
            .MaximumLength(FieldLimits.PersonName)
            .When(request => !string.IsNullOrWhiteSpace(request.Patronymic));

        RuleFor(request => request.PhoneNumber)
            .MaximumLength(FieldLimits.PhoneNumber)
            .Matches(ValidationConstants.AzerbaijaniMobilePhone)
            .WithMessage(ValidationConstants.AzerbaijaniMobilePhoneMessage)
            .When(request => !string.IsNullOrWhiteSpace(request.PhoneNumber));
    }
}
