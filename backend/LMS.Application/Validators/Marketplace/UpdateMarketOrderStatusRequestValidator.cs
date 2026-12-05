using FluentValidation;
using LMS.Domain.Enums;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Marketplace;

public class UpdateMarketOrderStatusRequestValidator : AbstractValidator<UpdateMarketOrderStatusRequest>
{
    public UpdateMarketOrderStatusRequestValidator()
    {
        RuleFor(request => request.Status)
            .NotNull()
            .Must(status => status is MarketOrderStatus.Fulfilled or MarketOrderStatus.Cancelled)
            .WithMessage("Orders can only be marked as fulfilled or cancelled.");
    }
}
