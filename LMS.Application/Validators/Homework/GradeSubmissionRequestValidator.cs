using FluentValidation;
using LMS.Application.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Homework;

public class GradeSubmissionRequestValidator : AbstractValidator<GradeSubmissionRequest>
{
    public GradeSubmissionRequestValidator()
    {
        RuleFor(request => request.Point)
            .NotNull()
            .WithMessage("Grade is required.");

        When(request => request.Point.HasValue, () =>
        {
            RuleFor(request => request.Point!.Value)
                .InclusiveBetween(AppConstants.MinMark, AppConstants.MaxMark)
                .WithMessage($"Grade must be between {AppConstants.MinMark} and {AppConstants.MaxMark}.");
        });

        RuleFor(request => request.Note!)
            .MaximumLength(FieldLimits.TeacherNote)
            .When(request => !string.IsNullOrWhiteSpace(request.Note));
    }
}
