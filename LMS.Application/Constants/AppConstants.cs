namespace LMS.Application.Constants;

public static class AppConstants
{
    public const int MinMark = 1;
    public const int MaxMark = 12;
    public const int MaxPageSize = 30;
    public const long MaxPhotoBytes = 5 * 1024 * 1024;
    public const long MaxAttachmentBytes = 20 * 1024 * 1024;
    public const int DashboardDefaultMonths = 6;
    public const int DashboardMaxMonths = 12;
    public const int RefreshWindowMinutes = 2;
    public const int MinPasswordLength = 6;
    public const string DefaultNewsBannerPath = "/uploads/defaults/news-banner.png";
}
