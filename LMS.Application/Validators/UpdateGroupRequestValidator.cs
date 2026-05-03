using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators;

public class UpdateGroupRequestValidator : AbstractValidator<UpdateGroupRequest>
{
    public UpdateGroupRequestValidator()
    {
        RuleFor(request => request.Name!)
            .NotEmpty()
            .When(request => request.Name is not null);

        RuleForEach(request => request.StudentIds ?? Enumerable.Empty<Guid>())
            .NotEqual(Guid.Empty)
            .When(request => request.StudentIds is not null);
    }
}
