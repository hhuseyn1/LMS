using FluentValidation;
using LMS.Application.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Student;

public class ReactivateStudentRequestValidator : AbstractValidator<ReactivateStudentRequest>
{
    public ReactivateStudentRequestValidator()
    {
        RuleFor(request => request.Email)
            .NotEmpty()
            .MaximumLength(FieldLimits.Email)
            .EmailAddress();
        RuleFor(request => request.NewPassword!).StrongPassword();
    }
}
