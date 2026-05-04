using FluentValidation;
using LMS.Application.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators;

public class GradeExamSubmissionRequestValidator : AbstractValidator<GradeExamSubmissionRequest>
{
    public GradeExamSubmissionRequestValidator()
    {
        RuleFor(request => request.Grade)
            .InclusiveBetween(AppConstants.MinMark, AppConstants.MaxMark)
            .WithMessage($"Grade must be between {AppConstants.MinMark} and {AppConstants.MaxMark}.");
    }
}
