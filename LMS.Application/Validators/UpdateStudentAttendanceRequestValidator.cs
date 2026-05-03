using FluentValidation;
using LMS.Application.Settings;
using LMS.Domain.Models.Requests;
using Microsoft.Extensions.Options;

namespace LMS.Application.Validators;

public class UpdateStudentAttendanceRequestValidator : AbstractValidator<UpdateStudentAttendanceRequest>
{
    public UpdateStudentAttendanceRequestValidator(IOptionsSnapshot<GradingSettings> gradingSettingsSnapshot)
    {
        var grading = gradingSettingsSnapshot.Value;

        RuleFor(request => request.Status)
            .IsInEnum()
            .WithMessage("Select a valid attendance status.");

        RuleFor(request => request.Mark)
            .Must(mark => !mark.HasValue ||
                         mark.Value >= grading.MinMark && mark.Value <= grading.MaxMark)
            .WithMessage($"Mark must be between {grading.MinMark} and {grading.MaxMark}.");
    }
}
