using FluentValidation;
using LMS.Application.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Student;

public class CreateStudentRequestValidator : AbstractValidator<CreateStudentRequest>
{
    public CreateStudentRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty();
        RuleFor(request => request.Surname).NotEmpty();
        RuleFor(request => request.Email).NotEmpty().EmailAddress();
        RuleFor(request => request.Password)
            .NotEmpty()
            .MinimumLength(AppConstants.MinPasswordLength);
    }
}
