using FluentValidation;
using LMS.Application.Settings;
using LMS.Domain.Models.Requests;
using Microsoft.Extensions.Options;

namespace LMS.Application.Validators;

public class CreateManagerRequestValidator : AbstractValidator<CreateManagerRequest>
{
    public CreateManagerRequestValidator(IOptions<AuthSettings> authOptions)
    {
        var minPasswordLength = authOptions.Value.MinPasswordLength;

        RuleFor(request => request.Name).NotEmpty();
        RuleFor(request => request.Surname).NotEmpty();
        RuleFor(request => request.Email).NotEmpty().EmailAddress();
        RuleFor(request => request.Password)
            .NotEmpty()
            .MinimumLength(minPasswordLength);
    }
}
