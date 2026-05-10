using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Exam;

public class CreateExamRequestValidator : AbstractValidator<CreateExamRequest>
{
    public CreateExamRequestValidator()
    {
        RuleFor(request => request.Title).NotEmpty().MaximumLength(200);
        RuleFor(request => request.GroupId).NotEqual(Guid.Empty);
        RuleFor(request => request.Deadline)
            .Must(deadline => deadline.Date >= DateTime.UtcNow.Date)
            .WithMessage("Deadline cannot be in the past.");
    }
}
