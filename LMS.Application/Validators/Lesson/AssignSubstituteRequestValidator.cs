using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Lesson;

public class AssignSubstituteRequestValidator : AbstractValidator<AssignSubstituteRequest>
{
    public AssignSubstituteRequestValidator()
    {
        RuleFor(request => request.SubstituteTeacherId!.Value)
            .NotEqual(Guid.Empty)
            .WithMessage("Select a valid substitute teacher.")
            .When(request => request.SubstituteTeacherId.HasValue);
    }
}
