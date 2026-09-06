namespace LMS.Admin.Services;

public static class TimeSpanExtensions
{

    public static string ToHourMinute(this TimeSpan value) => value.ToString(@"hh\:mm");
}
