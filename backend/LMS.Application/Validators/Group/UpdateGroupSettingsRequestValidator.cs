using LMS.Application.Constants;
using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Group;

public class UpdateGroupSettingsRequestValidator : AbstractValidator<UpdateGroupSettingsRequest>
{
    public UpdateGroupSettingsRequestValidator()
    {
        RuleFor(request => request.MaxStudent)
            .Must(max => !max.HasValue || max.Value is > 0 and <= AppConstants.MaxGroupCapacity)
            .WithMessage($"Maximum student count must be between 1 and {AppConstants.MaxGroupCapacity}.");
    }
}
