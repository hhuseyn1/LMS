using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators;

public class CreateGroupRequestValidator : AbstractValidator<CreateGroupRequest>
{
    public CreateGroupRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Group name is required.");
        RuleForEach(request => request.StudentIds ?? Enumerable.Empty<Guid>())
            .NotEqual(Guid.Empty).WithMessage("Select a valid student ID.");
    }
}
