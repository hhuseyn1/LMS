namespace LMS.API.Models.Requests;

public class CreateHomeworkForm
{
    public string? Title { get; set; }
    public string? Comment { get; set; }
    public DateTime? Deadline { get; set; }
    public Guid? GroupId { get; set; }
    public Guid? LessonId { get; set; }
    public IFormFile? File { get; set; }
    public IFormFile? Banner { get; set; }
}
