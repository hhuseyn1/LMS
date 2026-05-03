namespace LMS.Application.Services;

public interface IFileStorageService
{
    Task<string> SaveAsync(Stream content, string folder, string originalFileName, CancellationToken ct = default);

    void Delete(string storedPath);

    Stream OpenRead(string storedPath);

    bool Exists(string storedPath);

    string DefaultHomeworkBannerPath { get; }
}
