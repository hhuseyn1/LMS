using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.User;

public class SetUserDisabledRequestValidator : AbstractValidator<SetUserDisabledRequest>
{
    public SetUserDisabledRequestValidator()
    {
        // Without this, an empty body would silently re-enable the account.
        RuleFor(request => request.Disabled).NotNull();
    }
}
