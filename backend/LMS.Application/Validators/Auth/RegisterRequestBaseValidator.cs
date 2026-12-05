using FluentValidation;
using LMS.Application.Validators;
using LMS.Application.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Auth;

public class RegisterAdminRequestValidator : AbstractValidator<RegisterAdminRequest>
{
    public RegisterAdminRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(FieldLimits.PersonName);
        RuleFor(request => request.Surname).NotEmpty().MaximumLength(FieldLimits.PersonName);
        RuleFor(request => request.Email).NotEmpty().MaximumLength(FieldLimits.Email).EmailAddress();
        RuleFor(request => request.Password!).StrongPassword();
    }
}
