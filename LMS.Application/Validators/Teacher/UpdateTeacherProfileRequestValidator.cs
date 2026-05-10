using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Teacher;

public class UpdateTeacherProfileRequestValidator : AbstractValidator<UpdateTeacherProfileRequest>
{
    public UpdateTeacherProfileRequestValidator()
    {
        RuleFor(request => request.Patronymic)
            .MaximumLength(200)
            .When(request => !string.IsNullOrWhiteSpace(request.Patronymic));

        RuleFor(request => request.PhoneNumber)
            .MaximumLength(50)
            .When(request => !string.IsNullOrWhiteSpace(request.PhoneNumber));
    }
}
