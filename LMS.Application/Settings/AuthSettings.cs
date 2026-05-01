namespace LMS.Application.Settings;

public class AuthSettings
{
    public int AccessTokenMinutes { get; set; } = 30;
    public int RefreshWindowMinutes { get; set; } = 2;
    public int MinPasswordLength { get; set; } = 6;
}
