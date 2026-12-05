using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Course;

public class CreateCourseRequestValidator : AbstractValidator<CreateCourseRequest>
{
    public CreateCourseRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty().WithMessage("Course name is required.")
            .MaximumLength(200);

        RuleFor(request => request.Description!)
            .MaximumLength(1000)
            .When(request => !string.IsNullOrWhiteSpace(request.Description));
    }
}
