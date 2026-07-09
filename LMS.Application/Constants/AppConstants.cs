namespace LMS.Application.Constants;

public static class AppConstants
{
    public const int MinMark = 1;
    public const int MaxMark = 12;

    // Minimum passing exam grade on the 1-12 scale; used by track progress derivation.
    public const int PassMark = 6;

    public const int MaxPageSize = 30;
    public const int MaxGroupCapacity = 100;
    public const long MaxPhotoBytes = 5 * 1024 * 1024;
    public const long MaxAttachmentBytes = 20 * 1024 * 1024;
    public const int DashboardDefaultMonths = 6;
    public const int DashboardMaxMonths = 12;
    public const int RefreshWindowMinutes = 2;
    public const int MinPasswordLength = 6;
    public const int FreezeOverdueDays = 10;
    public const string DefaultNewsBannerPath = "/uploads/defaults/news-banner.png";

    public static readonly TimeSpan SessionCacheTtl = TimeSpan.FromMinutes(3);
    public static string SessionCacheKey(Guid sessionId) => $"session:{sessionId}";

    public static readonly HashSet<string> AllowedAttachmentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx",
        ".ppt", ".pptx", ".txt", ".zip", ".rar",
        ".jpg", ".jpeg", ".png", ".mp4", ".mp3"
    };
}
