namespace LMS.Application.Helpers;

public static class DeadlineHelper
{
    public static DateTime ToEndOfDay(DateTime date)
    {
        return date.Date.AddDays(1).AddTicks(-1);
    }

    public static DateTime? ToEndOfDay(DateTime? date)
    {
        return date.HasValue ? ToEndOfDay(date.Value) : null;
    }
}
