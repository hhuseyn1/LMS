namespace LMS.Application.Helpers;

public static class InstallmentMath
{
    /// <remarks>Splits a total into whole-cent installments; the last one absorbs any rounding remainder.</remarks>
    public static decimal[] Split(decimal total, int count)
    {
        if (count <= 0)
            throw new ArgumentOutOfRangeException(nameof(count));

        total = decimal.Round(total, 2, MidpointRounding.AwayFromZero);

        var each = decimal.Round(total / count, 2, MidpointRounding.ToZero);
        var amounts = Enumerable.Repeat(each, count).ToArray();
        amounts[^1] = total - each * (count - 1);

        return amounts;
    }

    public static long ToMinorUnits(decimal amount) =>
        decimal.ToInt64(decimal.Round(amount, 2, MidpointRounding.AwayFromZero) * 100m);
}
