using FluentValidation;
using LMS.Application.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Exam;

public class GradeExamSubmissionRequestValidator : AbstractValidator<GradeExamSubmissionRequest>
{
    public GradeExamSubmissionRequestValidator()
    {
        RuleFor(request => request.Grade)
            .InclusiveBetween(AppConstants.MinMark, AppConstants.MaxMark)
            .WithMessage($"Grade must be between {AppConstants.MinMark} and {AppConstants.MaxMark}.");
        RuleFor(request => request.FileVersion).NotNull();
        RuleFor(request => request.TeacherNote!)
            .MaximumLength(FieldLimits.TeacherNote)
            .When(request => request.TeacherNote is not null);
    }
}
