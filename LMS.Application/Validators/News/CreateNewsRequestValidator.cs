using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.News;

public class CreateNewsRequestValidator : AbstractValidator<CreateNewsRequest>
{
    public CreateNewsRequestValidator()
    {
        RuleFor(request => request.Title).NotEmpty();
        RuleFor(request => request.Description).NotEmpty();
        RuleFor(request => request.Banner).NotEmpty();
        RuleFor(request => request.Type).NotNull();
    }
}
