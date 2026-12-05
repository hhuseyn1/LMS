namespace LMS.Application.Models.Requests;

public class CreateHomeworkRequest
{
    public string? Title { get; set; }
    public string? Comment { get; set; }
    public DateTime? Deadline { get; set; }
    public Guid? GroupId { get; set; }
    public Guid? LessonId { get; set; }

    public Stream? File { get; set; }
    public string? FileName { get; set; }
    public long FileLength { get; set; }

    public Stream? Banner { get; set; }
    public string? BannerFileName { get; set; }
    public long BannerLength { get; set; }
}
