using FluentValidation;
using LMS.Application.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Student;

public class SubmitTeacherReviewRequestValidator : AbstractValidator<SubmitTeacherReviewRequest>
{
    public SubmitTeacherReviewRequestValidator()
    {
        RuleFor(request => request.LessonId).NotEqual(Guid.Empty).WithMessage("Select a lesson.");
        RuleFor(request => request.TeacherId).NotEqual(Guid.Empty).WithMessage("Select a teacher.");

        RuleFor(request => request.Stars)
            .InclusiveBetween(FieldLimits.MinStars, FieldLimits.MaxStars)
            .WithMessage($"Rating must be between {FieldLimits.MinStars} and {FieldLimits.MaxStars}.");

        RuleFor(request => request.Comment!)
            .MaximumLength(FieldLimits.ReviewComment)
            .When(request => request.Comment is not null);
    }
}
