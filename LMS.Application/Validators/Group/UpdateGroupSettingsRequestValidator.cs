using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Group;

public class UpdateGroupSettingsRequestValidator : AbstractValidator<UpdateGroupSettingsRequest>
{
    public UpdateGroupSettingsRequestValidator()
    {
        RuleFor(request => request.MaxStudent)
            .Must(max => !max.HasValue || max.Value > 0)
            .WithMessage("Maximum student count must be positive.");
    }
}
