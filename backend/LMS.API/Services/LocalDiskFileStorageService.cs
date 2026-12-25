using LMS.Application.Services;

namespace LMS.API.Services;

public class LocalDiskFileStorageService(IWebHostEnvironment env) : IFileStorageService
{
    private static readonly string[] PublicFolders =
    {
        "uploads/photos",
        "uploads/homework-banners",
        "uploads/defaults",
        "news-banners",
        "market-items"
    };

    private const string ForbiddenNameChars = "<>:\"|?*";

    // Linux limits a file name to 255 bytes, and a character can take 3 of them.
    private const int MaxFileNameLength = 80;

    private readonly IWebHostEnvironment _env = env;

    public string DefaultHomeworkBannerPath => "/uploads/defaults/homework-banner.png";

    private string PublicRoot => _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");

    private string PrivateRoot => Path.Combine(_env.ContentRootPath, "App_Data", "private");

    public async Task<string> SaveAsync(Stream content, string folder, string originalFileName, CancellationToken ct = default)
    {
        var safeName = CleanFileName(originalFileName);
        if (safeName.Length == 0)
            throw new ArgumentException("File name is required", nameof(originalFileName));

        var folderSegment = Normalize(folder);
        var subfolder = Guid.NewGuid().ToString("N");
        var relativePath = $"{folderSegment}/{subfolder}/{safeName}";

        var fullPath = Resolve(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var fileStream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(fileStream, ct);

        return IsPublic(relativePath) ? $"/{relativePath}" : relativePath;
    }

    public void Delete(string storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath)) return;

        foreach (var fullPath in Candidates(storedPath))
        {
            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
    }

    public Stream OpenRead(string storedPath)
    {
        var fullPath = Candidates(storedPath).FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException("File not found.");

        return new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    public bool Exists(string storedPath)
    {
        return !string.IsNullOrWhiteSpace(storedPath) && Candidates(storedPath).Any(File.Exists);
    }

    private List<string> Candidates(string storedPath)
    {
        var relativePath = Normalize(storedPath);
        if (storedPath.Contains('\\') || relativePath.Split('/').Contains(".."))
            return [];

        var candidates = new List<string>(2);

        try
        {
            candidates.Add(Resolve(relativePath));

            if (!IsPublic(relativePath))
                candidates.Add(ResolveUnder(PublicRoot, relativePath));
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }

        return candidates;
    }

    private string Resolve(string relativePath) =>
        ResolveUnder(IsPublic(relativePath) ? PublicRoot : PrivateRoot, relativePath);

    private static string ResolveUnder(string root, string relativePath)
    {
        var rootFull = Path.GetFullPath(root);
        var fullPath = Path.GetFullPath(Path.Combine(rootFull, relativePath));

        if (!fullPath.StartsWith(rootFull + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new UnauthorizedAccessException("Invalid file path.");

        return fullPath;
    }

    /// <summary>
    /// Reduces an uploaded file name to a plain name, so the stored path is the same path that is later read or deleted.
    /// Backslashes are separators here on every OS; Path.GetFileName alone only treats them that way on Windows.
    /// </summary>
    private static string CleanFileName(string originalFileName)
    {
        var name = Path.GetFileName(originalFileName.Replace('\\', '/'));
        name = string.Concat(name.Where(c => !char.IsControl(c) && !ForbiddenNameChars.Contains(c))).Trim();

        if (name is "." or "..")
            return string.Empty;

        if (name.Length <= MaxFileNameLength)
            return name;

        var extension = Path.GetExtension(name);
        if (extension.Length >= MaxFileNameLength)
            extension = string.Empty;

        var stem = name[..(MaxFileNameLength - extension.Length)];
        if (char.IsHighSurrogate(stem[^1]))
            stem = stem[..^1];

        return stem + extension;
    }

    private static string Normalize(string path) =>
        string.Join('/', path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries));

    private static bool IsPublic(string relativePath) =>
        PublicFolders.Any(prefix =>
            relativePath.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
            relativePath.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase));
}
