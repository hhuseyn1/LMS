using Microsoft.AspNetCore.Components.Forms;

namespace LMS.Admin.Models;

public class UpdateHomeworkFormModel
{
    public string? Title { get; set; }
    public string? Comment { get; set; }
    public DateTime? Deadline { get; set; }
    public Guid? LessonId { get; set; }
    public IBrowserFile? File { get; set; }
}
