using LMS.Domain.Enums;
using LMS.Domain.Models;

namespace LMS.Domain.Entities;

public class News : BaseEntity
{
    public News()
    {
        Title = null!;
        Description = null!;
    }

    public News(string title, string description, string? banner, NewsTypes type) : this()
    {
        Title = title;
        Description = description;
        Banner = banner;
        Type = type;
        Created = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
    }

    public Guid Id { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string? Banner { get; set; }
    public NewsTypes Type { get; set; }
}
