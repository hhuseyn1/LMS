using Microsoft.AspNetCore.Components.Forms;

namespace LMS.Admin.Models;

public class SubmitHomeworkFormModel
{
    public string? Note { get; set; }
    public IBrowserFile? File { get; set; }
}
