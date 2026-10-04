using FluentValidation;
using LMS.Application.Helpers;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Marketplace;

public class CreateMarketItemRequestValidator : AbstractValidator<CreateMarketItemRequest>
{
    public CreateMarketItemRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(150);
        RuleFor(request => request.Description!).MaximumLength(1000).When(request => request.Description is not null);
        RuleFor(request => request.ImageUrl!)
            .MaximumLength(500)
            .Must(ImageUploadHelper.IsSafeImageReference)
            .WithMessage("The image must be an http(s) link or an uploaded image.")
            .When(request => request.ImageUrl is not null);
        RuleFor(request => request.Price).NotNull().GreaterThan(0);
        RuleFor(request => request.Stock!.Value).GreaterThanOrEqualTo(0).When(request => request.Stock.HasValue);
    }
}
