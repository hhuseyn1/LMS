using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Course;

public class UpdateCourseRequestValidator : AbstractValidator<UpdateCourseRequest>
{
    public UpdateCourseRequestValidator()
    {
        RuleFor(request => request.Name!)
            .NotEmpty()
            .MaximumLength(200)
            .When(request => request.Name is not null);

        RuleFor(request => request.Description!)
            .MaximumLength(1000)
            .When(request => !string.IsNullOrWhiteSpace(request.Description));
    }
}
