using FluentValidation;
using LMS.Application.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Student;

public class UpdateStudentAttendanceRequestValidator : AbstractValidator<UpdateStudentAttendanceRequest>
{
    public UpdateStudentAttendanceRequestValidator()
    {
        RuleFor(request => request.Status)
            .IsInEnum()
            .WithMessage("Select a valid attendance status.");

        RuleFor(request => request.Mark)
            .Must(mark => !mark.HasValue ||
                         mark.Value >= AppConstants.MinMark && mark.Value <= AppConstants.MaxMark)
            .WithMessage($"Mark must be between {AppConstants.MinMark} and {AppConstants.MaxMark}.");
    }
}
