using FluentValidation;
using LMS.Application.Models.Requests;

namespace LMS.Application.Validators.Support;

public class CreateSupportTicketRequestValidator : AbstractValidator<CreateSupportTicketRequest>
{
    public const int MaxTitleLength = 200;
    public const int MaxMessageLength = 2000;

    public CreateSupportTicketRequestValidator()
    {
        RuleFor(request => request.Title)
            .NotEmpty()
            .MaximumLength(MaxTitleLength);

        RuleFor(request => request.InitialMessage)
            .NotEmpty()
            .MaximumLength(MaxMessageLength);
    }
}
