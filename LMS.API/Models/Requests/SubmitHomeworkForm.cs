namespace LMS.API.Models.Requests;

public class SubmitHomeworkForm
{
    public IFormFile? File { get; set; }
    public string? Note { get; set; }
}
