namespace LMS.Admin.Services;

public static class TimeSpanExtensions
{
    /// <summary>
    /// Formats a <see cref="TimeSpan"/> as hours:minutes, e.g. "09:05".
    /// Note: the colon must be escaped in a TimeSpan custom format string —
    /// "HH:mm" is a DateTime specifier and throws <see cref="FormatException"/>
    /// when used on a TimeSpan.
    /// </summary>
    public static string ToHourMinute(this TimeSpan value) => value.ToString(@"hh\:mm");
}
