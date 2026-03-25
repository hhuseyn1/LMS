using LMS.Admin.Enums;

namespace LMS.Admin.Models;

public class ToastModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Message { get; set; } = "";
    public ToastTypes Type { get; set; }
    public int Duration { get; set; } = 5000;
}