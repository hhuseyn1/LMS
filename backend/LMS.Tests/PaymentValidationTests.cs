using LMS.Application.Helpers;
using LMS.Application.Validators.Payment;
using LMS.Domain.Models.Requests;

namespace LMS.Tests;

public class PaymentValidationTests
{
    private static CreatePaymentScheduleRequest Valid() => new()
    {
        Description = "Plan",
        Installments = [new CreateInstallmentRequest { Amount = 100.50m, DueDate = DateOnly.FromDateTime(DateTime.UtcNow), Label = "One" }]
    };

    [Fact]
    public void ValidSchedule_Passes() =>
        Assert.True(new CreatePaymentScheduleRequestValidator().Validate(Valid()).IsValid);

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1_000_001)]
    [InlineData(10.123)]
    public void BadAmounts_AreRejected(double amount)
    {
        var request = Valid();
        request.Installments[0].Amount = (decimal)amount;

        Assert.False(new CreatePaymentScheduleRequestValidator().Validate(request).IsValid);
    }

    [Fact]
    public void EmptyOrOversizedSchedules_AreRejected()
    {
        var validator = new CreatePaymentScheduleRequestValidator();

        Assert.False(validator.Validate(new CreatePaymentScheduleRequest()).IsValid);

        var many = Valid();
        many.Installments = Enumerable.Repeat(many.Installments[0], 61).ToArray();
        Assert.False(validator.Validate(many).IsValid);
    }

    [Fact]
    public void OversizedLabel_IsRejected()
    {
        var request = Valid();
        request.Installments[0].Label = new string('x', 201);

        Assert.False(new CreatePaymentScheduleRequestValidator().Validate(request).IsValid);
    }

    [Theory]
    [InlineData(100, 3)]
    [InlineData(100.01, 7)]
    [InlineData(0.05, 3)]
    [InlineData(999999.99, 12)]
    public void Split_SumsExactlyToTheTotal(double total, int count)
    {
        var amounts = InstallmentMath.Split((decimal)total, count);

        Assert.Equal(count, amounts.Length);
        Assert.Equal(decimal.Round((decimal)total, 2), amounts.Sum());
        Assert.All(amounts, amount => Assert.Equal(decimal.Round(amount, 2), amount));
    }

    [Theory]
    [InlineData(33.33, 3333)]
    [InlineData(0.07, 7)]
    [InlineData(19.99, 1999)]
    public void MinorUnits_AreExact(double amount, long expected) =>
        Assert.Equal(expected, InstallmentMath.ToMinorUnits((decimal)amount));
}
