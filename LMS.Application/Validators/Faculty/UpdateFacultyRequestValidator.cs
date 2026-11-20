using LMS.Application.Constants;
using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Faculty;

public class UpdateFacultyRequestValidator : AbstractValidator<UpdateFacultyRequest>
{
    public UpdateFacultyRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(FieldLimits.CatalogName);

        RuleFor(request => request.BasePrice!.Value)
            .Must(price => price > 0 && price <= FieldLimits.MaxMoneyAmount && decimal.Round(price, 2) == price)
            .WithMessage("The base price must be between 0.01 and 1,000,000 with at most 2 decimal places.")
            .When(request => request.BasePrice.HasValue);
    }
}
