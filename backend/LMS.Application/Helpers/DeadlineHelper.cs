using LMS.Domain.Models;

namespace LMS.Application.Helpers;

public static class DeadlineHelper
{
    public static DateTime ToEndOfDay(DateTime date)
    {
        var bakuEndOfDay = date.Date.AddDays(1).AddTicks(-1);
        return bakuEndOfDay.AddHours(-Localization.TimeZoneOffsetHours);
    }

    public static DateTime? ToEndOfDay(DateTime? date)
    {
        return date.HasValue ? ToEndOfDay(date.Value) : null;
    }
}
