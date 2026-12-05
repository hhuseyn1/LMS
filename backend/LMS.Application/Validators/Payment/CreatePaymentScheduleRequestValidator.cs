using FluentValidation;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Validators.Payment;

public class CreatePaymentScheduleRequestValidator : AbstractValidator<CreatePaymentScheduleRequest>
{
    public const decimal MaxAmount = 1_000_000m;
    public const int MaxInstallments = 60;

    public CreatePaymentScheduleRequestValidator()
    {
        RuleFor(request => request.Description!)
            .MaximumLength(500)
            .When(request => request.Description is not null);

        RuleFor(request => request.Installments)
            .NotEmpty()
            .WithMessage("Add at least one installment.")
            .Must(installments => installments.Length <= MaxInstallments)
            .WithMessage($"A schedule can have at most {MaxInstallments} installments.");

        RuleForEach(request => request.Installments).ChildRules(installment =>
        {
            installment.RuleFor(item => item.Amount)
                .GreaterThan(0)
                .WithMessage("Installment amounts must be greater than 0.")
                .LessThanOrEqualTo(MaxAmount)
                .WithMessage($"Installment amounts cannot exceed {MaxAmount:N0}.")
                .Must(amount => decimal.Round(amount, 2) == amount)
                .WithMessage("Installment amounts can have at most 2 decimal places.");

            installment.RuleFor(item => item.DueDate)
                .Must(date => date >= new DateOnly(2000, 1, 1) && date <= DateOnly.FromDateTime(DateTime.UtcNow).AddYears(10))
                .WithMessage("Installment due dates must be within the next 10 years.");

            installment.RuleFor(item => item.Label!)
                .MaximumLength(200)
                .When(item => item.Label is not null);
        });
    }
}
