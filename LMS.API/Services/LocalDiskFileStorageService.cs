using LMS.Application.Services;

namespace LMS.API.Services;

public class LocalDiskFileStorageService(IWebHostEnvironment env) : IFileStorageService
{
    private readonly IWebHostEnvironment _env = env;

    public string DefaultHomeworkBannerPath => "/uploads/defaults/homework-banner.png";

    public async Task<string> SaveAsync(Stream content, string folder, string originalFileName, CancellationToken ct = default)
    {
        var safeName = Path.GetFileName(originalFileName);
        if (string.IsNullOrWhiteSpace(safeName))
            throw new ArgumentException("File name is required", nameof(originalFileName));

        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var subfolder = Guid.NewGuid().ToString("N");
        var folderSegment = folder.TrimStart('/', '\\');
        var folderPath = Path.Combine(webRoot, folderSegment, subfolder);
        Directory.CreateDirectory(folderPath);

        var fullPath = Path.Combine(folderPath, safeName);

        await using var fileStream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(fileStream, ct);

        return $"/{folderSegment.Replace('\\', '/')}/{subfolder}/{safeName}".Replace("\\", "/");
    }

    public void Delete(string storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath)) return;
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var fullPath = Path.Combine(webRoot, storedPath.TrimStart('/', '\\'));
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }

    public Stream OpenRead(string storedPath)
    {
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var fullPath = Path.Combine(webRoot, storedPath.TrimStart('/', '\\'));
        return new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    public bool Exists(string storedPath)
    {
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var fullPath = Path.Combine(webRoot, storedPath.TrimStart('/', '\\'));
        return File.Exists(fullPath);
    }
}
