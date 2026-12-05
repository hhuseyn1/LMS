using FluentValidation;
using LMS.Application.Constants;

namespace LMS.Application.Validators;

public static class PasswordRules
{
    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule
            .NotEmpty()
            .MinimumLength(AppConstants.MinPasswordLength)
            .MaximumLength(AppConstants.MaxPasswordLength)
            .Must(password => password.Any(char.IsLetter) && password.Any(char.IsDigit))
            .WithMessage("The password must contain at least one letter and one number.");
}
