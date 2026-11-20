using FluentValidation;
using LMS.Application.Validators;
using LMS.Application.Constants;
using LMS.Domain.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Student;

public class CreateStudentRequestValidator : AbstractValidator<CreateStudentRequest>
{
    public CreateStudentRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(FieldLimits.PersonName);
        RuleFor(request => request.Surname).NotEmpty().MaximumLength(FieldLimits.PersonName);
        RuleFor(request => request.Email).NotEmpty().MaximumLength(FieldLimits.Email).EmailAddress();
        RuleFor(request => request.Password!).StrongPassword();

        RuleFor(request => request.PhoneNumber!)
            .Matches(ValidationConstants.AzerbaijaniMobilePhone)
            .WithMessage(ValidationConstants.AzerbaijaniMobilePhoneMessage)
            .When(request => !string.IsNullOrWhiteSpace(request.PhoneNumber));
    }
}
