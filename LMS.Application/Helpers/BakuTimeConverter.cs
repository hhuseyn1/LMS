using LMS.Domain.Models;

namespace LMS.Application.Helpers;

public static class BakuTimeConverter
{
    public static DateTime ToBaku(DateTime utc)
    {
        return DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddHours(Localization.TimeZoneOffsetHours);
    }

    public static DateTime? ToBaku(DateTime? utc)
    {
        return utc.HasValue ? ToBaku(utc.Value) : null;
    }
}
