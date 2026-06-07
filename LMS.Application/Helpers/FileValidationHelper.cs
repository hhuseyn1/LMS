using LMS.Application.Constants;
using LMS.Domain.Exceptions;

namespace LMS.Application.Helpers;

public static class FileValidationHelper
{
    public static void ValidateAttachment(string? fileName, long length)
    {
        if (length > AppConstants.MaxAttachmentBytes)
            throw new ParameterValidationException("file",
                $"File exceeds {AppConstants.MaxAttachmentBytes / (1024 * 1024)} MB limit.");

        var ext = Path.GetExtension(fileName ?? string.Empty);
        if (string.IsNullOrEmpty(ext) || !AppConstants.AllowedAttachmentExtensions.Contains(ext))
            throw new ParameterValidationException("file",
                $"File type '{ext}' is not allowed.");
    }
}
