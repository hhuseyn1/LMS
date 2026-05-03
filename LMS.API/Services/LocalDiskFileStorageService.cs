using LMS.Application.Services;

namespace LMS.API.Services;

public class LocalDiskFileStorageService(IWebHostEnvironment env) : IFileStorageService
{
    private readonly IWebHostEnvironment _env = env;

    public string DefaultHomeworkBannerPath => "/uploads/defaults/homework-banner.png";

    public async Task<string> SaveAsync(Stream content, string folder, string originalFileName, CancellationToken ct = default)
    {
        var safeFolder = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), folder.TrimStart('/', '\\'));
        Directory.CreateDirectory(safeFolder);

        var ext = Path.GetExtension(originalFileName);
        var fileName = $"{Guid.NewGuid()}{ext}";
        var fullPath = Path.Combine(safeFolder, fileName);

        await using var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(fs, ct);

        return $"/{folder.Trim('/', '\\').Replace('\\', '/')}/{fileName}";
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
