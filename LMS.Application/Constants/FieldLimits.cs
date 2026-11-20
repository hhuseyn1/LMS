namespace LMS.Application.Constants;

/// <summary>
/// Column lengths and value ranges mirrored from the EF Core configurations, so that
/// over-long or out-of-range input fails validation with a 400 instead of failing in
/// the database with a 500.
/// </summary>
public static class FieldLimits
{
    public const int PersonName = 50;
    public const int Email = 100;
    public const int PhoneNumber = 30;

    public const int RoomName = 100;
    public const int CatalogName = 200;

    public const int NewsTitle = 200;
    public const int NewsDescription = 2000;

    public const int LessonTopic = 500;
    public const int LessonNote = 1000;
    public const int AttendanceNote = 1000;

    public const int HomeworkComment = 1000;
    public const int TeacherNote = 1000;
    public const int RejectionReason = 500;
    public const int SubmissionNote = 1000;

    public const int StudentComment = 1000;
    public const int ReviewComment = 500;
    public const int LeaveReason = 500;

    public const int MinStars = 1;
    public const int MaxStars = 5;

    public const decimal MaxMoneyAmount = 1_000_000m;
    public const int MaxCheckoutInstallments = 60;
}
