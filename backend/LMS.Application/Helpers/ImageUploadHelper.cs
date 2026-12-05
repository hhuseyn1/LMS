using LMS.Application.Constants;
using LMS.Domain.Exceptions;

namespace LMS.Application.Helpers;

public static class ImageUploadHelper
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    /// <summary>
    /// Accepts only JPG, PNG and WebP: the extension, the size and the file's leading bytes must all agree.
    /// Returns a seekable stream positioned at the start.
    /// </summary>
    public static async Task<Stream> ValidateAsync(Stream? content, string? fileName, long maxBytes = AppConstants.MaxPhotoBytes, CancellationToken ct = default)
    {
        const string invalid = "Upload a JPG, PNG or WebP image.";

        var extension = Path.GetExtension(fileName ?? string.Empty);
        if (content is null || !AllowedExtensions.Contains(extension))
            throw new ParameterValidationException("file", invalid);

        var seekable = content;
        if (!content.CanSeek)
        {
            var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, ct);
            seekable = buffer;
        }

        if (seekable.Length == 0 || seekable.Length > maxBytes)
            throw new ParameterValidationException("file", $"The image must be between 1 byte and {maxBytes / (1024 * 1024)} MB.");

        var header = new byte[12];
        seekable.Position = 0;
        var read = await seekable.ReadAsync(header, ct);
        seekable.Position = 0;

        if (!MatchesSignature(extension.ToLowerInvariant(), header.AsSpan(0, read)))
            throw new ParameterValidationException("file", invalid);

        return seekable;
    }

    /// <summary>Image references stored on records must be http(s) URLs or site-relative paths.</summary>
    public static bool IsSafeImageReference(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (value.StartsWith("//", StringComparison.Ordinal) || value.Contains('\\'))
            return false;

        if (value.StartsWith('/'))
            return true;

        return Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";
    }

    private static bool MatchesSignature(string extension, ReadOnlySpan<byte> header) => extension switch
    {
        ".jpg" or ".jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
        ".png" => header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
        ".webp" => header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8),
        _ => false
    };
}
