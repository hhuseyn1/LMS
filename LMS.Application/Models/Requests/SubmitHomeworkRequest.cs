namespace LMS.Application.Models.Requests;

public class SubmitHomeworkRequest
{
    public Stream? File { get; set; }
    public string? FileName { get; set; }
    public long FileLength { get; set; }
    public string? Note { get; set; }
}
