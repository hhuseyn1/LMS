namespace LMS.Infrastructure.Settings;

public class ApiSettings
{
    public string PostgresConnectionString { get; set; } = null!;
    public string? ElasticsearchBaseAddress { get; set; }
    public string[] AllowedOrigins { get; set; } = [];
}
