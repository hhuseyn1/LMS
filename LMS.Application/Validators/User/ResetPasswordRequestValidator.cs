using FluentValidation;
using LMS.Application.Constants;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.User;

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(request => request.NewPassword)
            .NotEmpty()
            .MinimumLength(AppConstants.MinPasswordLength);
    }
}
