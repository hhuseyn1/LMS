using LMS.Application.Constants;
using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Group;

public class CreateGroupRequestValidator : AbstractValidator<CreateGroupRequest>
{
    public CreateGroupRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Group name is required.").MaximumLength(FieldLimits.CatalogName);
        When(request => request.StudentIds is not null && request.StudentIds.Any(), () =>
        {
            RuleForEach(request => request.StudentIds!)
                .NotEqual(Guid.Empty).WithMessage("Select a valid student ID.");
        });
    }
}
