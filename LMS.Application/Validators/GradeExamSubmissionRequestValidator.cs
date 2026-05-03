using FluentValidation;
using LMS.Application.Settings;
using LMS.Domain.Models.Requests;
using Microsoft.Extensions.Options;

namespace LMS.Application.Validators;

public class GradeExamSubmissionRequestValidator : AbstractValidator<GradeExamSubmissionRequest>
{
    public GradeExamSubmissionRequestValidator(IOptionsSnapshot<GradingSettings> gradingSettingsSnapshot)
    {
        var grading = gradingSettingsSnapshot.Value;

        RuleFor(request => request.Grade)
            .InclusiveBetween(grading.MinMark, grading.MaxMark)
            .WithMessage($"Grade must be between {grading.MinMark} and {grading.MaxMark}.");
    }
}
