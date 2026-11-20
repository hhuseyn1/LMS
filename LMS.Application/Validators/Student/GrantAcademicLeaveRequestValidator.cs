using FluentValidation;
using LMS.Application.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Student;

public class GrantAcademicLeaveRequestValidator : AbstractValidator<GrantAcademicLeaveRequest>
{
    public GrantAcademicLeaveRequestValidator()
    {
        RuleFor(request => request.StartDate)
            .NotEqual(default(DateOnly))
            .WithMessage("A start date is required.");

        RuleFor(request => request.EndDate!.Value)
            .GreaterThan(request => request.StartDate)
            .WithMessage("End date must be after the start date.")
            .When(request => request.EndDate.HasValue);

        RuleFor(request => request.Reason!)
            .MaximumLength(FieldLimits.LeaveReason)
            .When(request => request.Reason is not null);
    }
}
