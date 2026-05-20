using LMS.Domain.Enums;
using LMS.Domain.Models;

namespace LMS.Admin.Models;

public class NewsTableItem(NewsModel news)
{
    public Guid Id { get; set; } = news.Id;
    public string? Title { get; set; } = news.Title;
    public string? Description { get; set; } = news.Description;
    public string? Banner { get; set; } = news.Banner;
    public string Type { get; set; } = news.Type == NewsTypes.Teacher ? "Teacher" : "General";
    public DateTime Created { get; set; } = news.Created;
}