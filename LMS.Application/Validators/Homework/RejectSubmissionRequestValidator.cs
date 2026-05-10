using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Homework;

public class RejectSubmissionRequestValidator : AbstractValidator<RejectSubmissionRequest>
{
    public RejectSubmissionRequestValidator()
    {
        RuleFor(request => request.Reason!)
            .MaximumLength(2000)
            .When(request => !string.IsNullOrWhiteSpace(request.Reason));
    }
}
