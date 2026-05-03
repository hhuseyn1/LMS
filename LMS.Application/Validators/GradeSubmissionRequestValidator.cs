using FluentValidation;
using LMS.Application.Settings;
using LMS.Domain.Models.Requests;
using Microsoft.Extensions.Options;

namespace LMS.Application.Validators;

public class GradeSubmissionRequestValidator : AbstractValidator<GradeSubmissionRequest>
{
    public GradeSubmissionRequestValidator(IOptionsSnapshot<GradingSettings> gradingSettingsSnapshot)
    {
        var grading = gradingSettingsSnapshot.Value;

        RuleFor(request => request.Point)
            .NotNull()
            .WithMessage("Grade is required.");

        When(request => request.Point.HasValue, () =>
        {
            RuleFor(request => request.Point!.Value)
                .InclusiveBetween(grading.MinMark, grading.MaxMark)
                .WithMessage($"Grade must be between {grading.MinMark} and {grading.MaxMark}.");
        });

        RuleFor(request => request.Note!)
            .MaximumLength(2000)
            .When(request => !string.IsNullOrWhiteSpace(request.Note));
    }
}
