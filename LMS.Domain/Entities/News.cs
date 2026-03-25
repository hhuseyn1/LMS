using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

public class News : BaseEntity
{
    public News(string title, string description, string? banner, NewsTypes type)
    {
        Title = title;
        Description = description;
        Banner = banner;
        Type = type;
        Created = DateTime.UtcNow;
    }

    public Guid Id { get; set; }
    public string Title { get; set; } 
    public string Description { get; set; } 
    public string? Banner { get; set; }
    public NewsTypes Type { get; set; }
}
