using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.News;

public class UpdateNewsRequestValidator : AbstractValidator<UpdateNewsRequest>
{
    public UpdateNewsRequestValidator()
    {
        RuleFor(request => request.Title!)
            .NotEmpty()
            .When(request => request.Title is not null);

        When(request => request.Type.HasValue, () =>
        {
            RuleFor(request => request.Type!.Value)
                .IsInEnum()
                .WithMessage("Select a valid news type.");
        });

        RuleFor(request => request.Description!)
            .MaximumLength(10000)
            .When(request => !string.IsNullOrWhiteSpace(request.Description));

        RuleFor(request => request.Banner!)
            .MaximumLength(2000)
            .When(request => !string.IsNullOrWhiteSpace(request.Banner));
    }
}
