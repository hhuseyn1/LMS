using LMS.Domain.Models;

namespace LMS.Domain.Entities;

public class Room : BaseEntity
{
    public Room()
    {
        Lessons = [];
        Name = null!;
    }

    public Room(string name) : this()
    {
        Name = name;
        Created = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
        IsAvailable = true;
    }

    public int Id { get; set; }

    public string Name { get; set; }

    public bool IsAvailable { get; set; }

    public ICollection<Lesson> Lessons { get; set; }
}
