using LMS.Domain.Models;

namespace LMS.Application.Helpers;

public static class BakuTimeConverter
{

    public static DateTime Now => ToBaku(DateTime.UtcNow);
    public static DateOnly Today => DateOnly.FromDateTime(Now);

    public static DateTime ToBaku(DateTime utc)
    {
        return DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddHours(Localization.TimeZoneOffsetHours);
    }

    /// <summary>The UTC instant at which the given local calendar day starts.</summary>
    public static DateTime StartOfDayUtc(DateOnly date)
    {
        return DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue).AddHours(-Localization.TimeZoneOffsetHours), DateTimeKind.Utc);
    }

    public static DateTime? ToBaku(DateTime? utc)
    {
        return utc.HasValue ? ToBaku(utc.Value) : null;
    }
}
