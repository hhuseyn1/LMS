namespace LMS.Admin.Services;

public class PhotoUrlHelper(IConfiguration configuration)
{
    private readonly string _apiBaseUrl = configuration["ApplicationSettings:ApiBaseAddress"]? 
        .TrimEnd('/') ?? "http://localhost:9090";

    public string GetFullUrl(string? relativeUrl)
    {
        if (string.IsNullOrEmpty(relativeUrl))
            return string.Empty;

        if (relativeUrl.StartsWith("http"))
            return relativeUrl;

        return $"{_apiBaseUrl}{relativeUrl}";
    }
}