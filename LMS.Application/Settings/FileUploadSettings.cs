namespace LMS.Application.Settings;

public class FileUploadSettings
{
    public long MaxPhotoBytes { get; set; } = 5 * 1024 * 1024;
    public long MaxAttachmentBytes { get; set; } = 20 * 1024 * 1024;
}
