using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using LMS.Application.Services;
using LMS.Infrastructure.Settings;
using Microsoft.Extensions.Options;

namespace LMS.Infrastructure.Services;

public class AzureBlobFileStorageService : IFileStorageService
{
    private static readonly string[] PublicFolders =
    {
        "uploads/photos",
        "news-banners",
        "uploads/homework-banners",
        "market-items"
    };

    private readonly BlobStorageSettings _settings;
    private readonly BlobServiceClient _blobServiceClient;

    public AzureBlobFileStorageService(IOptions<BlobStorageSettings> options)
    {
        _settings = options.Value;
        _blobServiceClient = new BlobServiceClient(_settings.ConnectionString);
    }

    public string DefaultHomeworkBannerPath => "/uploads/defaults/homework-banner.png";

    public async Task<string> SaveAsync(Stream content, string folder, string originalFileName, CancellationToken ct = default)
    {
        var safeName = Path.GetFileName(originalFileName);
        if (string.IsNullOrWhiteSpace(safeName))
            throw new ArgumentException("File name is required", nameof(originalFileName));

        var folderSegment = folder.Trim('/', '\\').Replace('\\', '/');
        var blobKey = $"{folderSegment}/{Guid.NewGuid():N}/{safeName}";

        var blobClient = GetContainer(folderSegment).GetBlobClient(blobKey);

        var options = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = GetContentType(safeName) }
        };

        await blobClient.UploadAsync(content, options, ct);

        return IsPublic(folderSegment) ? blobClient.Uri.ToString() : blobKey;
    }

    public void Delete(string storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath)) return;

        var blobKey = ExtractBlobKey(storedPath);
        if (string.IsNullOrEmpty(blobKey)) return;

        GetContainer(blobKey).GetBlobClient(blobKey).DeleteIfExists();
    }

    public Stream OpenRead(string storedPath)
    {
        var blobKey = ExtractBlobKey(storedPath);
        return GetContainer(blobKey).GetBlobClient(blobKey).OpenRead();
    }

    public bool Exists(string storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath)) return false;

        var blobKey = ExtractBlobKey(storedPath);
        return GetContainer(blobKey).GetBlobClient(blobKey).Exists().Value;
    }

    private BlobContainerClient GetContainer(string folderOrKey)
    {
        var containerName = IsPublic(folderOrKey)
            ? _settings.PublicContainerName
            : _settings.PrivateContainerName;

        return _blobServiceClient.GetBlobContainerClient(containerName);
    }

    private static bool IsPublic(string folderOrKey)
    {
        var normalized = folderOrKey.TrimStart('/', '\\');

        return PublicFolders.Any(prefix =>
            normalized.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
            normalized.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase));
    }

    private static string ExtractBlobKey(string path)
    {
        if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            var absolutePath = new Uri(path).AbsolutePath.TrimStart('/');
            var separatorIndex = absolutePath.IndexOf('/');
            return separatorIndex < 0
                ? string.Empty
                : Uri.UnescapeDataString(absolutePath[(separatorIndex + 1)..]);
        }

        return path.TrimStart('/', '\\');
    }

    private static string GetContentType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".pdf" => "application/pdf",
            ".doc" or ".docx" => "application/msword",
            ".zip" => "application/zip",
            _ => "application/octet-stream"
        };
    }
}
