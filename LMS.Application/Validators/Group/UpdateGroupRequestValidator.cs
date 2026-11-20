using LMS.Application.Constants;
using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Group;

public class UpdateGroupRequestValidator : AbstractValidator<UpdateGroupRequest>
{
    public UpdateGroupRequestValidator()
    {
        RuleFor(request => request.Name!)
            .NotEmpty()
            .MaximumLength(FieldLimits.CatalogName)
            .When(request => request.Name is not null);

        When(request => request.StudentIds is not null && request.StudentIds.Any(), () =>
        {
            RuleForEach(request => request.StudentIds!)
                .NotEqual(Guid.Empty).WithMessage("Select a valid student ID.");
        });
    }
}
