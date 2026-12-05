using LMS.Application.Constants;
using FluentValidation;
using LMS.Application.Helpers;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.News;

public class CreateNewsRequestValidator : AbstractValidator<CreateNewsRequest>
{
    public CreateNewsRequestValidator()
    {
        RuleFor(request => request.Title).NotEmpty().MaximumLength(FieldLimits.NewsTitle);
        RuleFor(request => request.Description).NotEmpty().MaximumLength(FieldLimits.NewsDescription);
        RuleFor(request => request.Banner)
            .NotEmpty()
            .MaximumLength(500)
            .Must(ImageUploadHelper.IsSafeImageReference)
            .WithMessage("The banner must be an http(s) link or an uploaded image.");
        RuleFor(request => request.Type).NotNull().IsInEnum();
    }
}
