using FluentValidation;
using LMS.Application.Settings;
using LMS.Domain.Models.Requests;
using Microsoft.Extensions.Options;

namespace LMS.Application.Validators;

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator(IOptions<AuthSettings> authOptions)
    {
        var minPasswordLength = authOptions.Value.MinPasswordLength;

        RuleFor(request => request.NewPassword)
            .NotEmpty()
            .MinimumLength(minPasswordLength);
    }
}
