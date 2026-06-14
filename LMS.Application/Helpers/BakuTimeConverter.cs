using LMS.Domain.Models;

namespace LMS.Application.Helpers;

public static class BakuTimeConverter
{
    // Current Baku wall-clock time / date, independent of server or browser timezone.
    public static DateTime Now => ToBaku(DateTime.UtcNow);
    public static DateOnly Today => DateOnly.FromDateTime(Now);

    public static DateTime ToBaku(DateTime utc)
    {
        return DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddHours(Localization.TimeZoneOffsetHours);
    }

    public static DateTime? ToBaku(DateTime? utc)
    {
        return utc.HasValue ? ToBaku(utc.Value) : null;
    }
}
