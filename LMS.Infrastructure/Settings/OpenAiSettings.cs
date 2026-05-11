namespace LMS.Infrastructure.Settings;

public class OpenAiSettings
{
    public string ApiKey { get; set; } = null!;
    public string Model { get; set; } = "gpt-4o-mini";
}
