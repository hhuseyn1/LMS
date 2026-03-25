namespace LMS.Domain.Entities;

public class Room : BaseEntity
{
    public Room(string name)
    {
        Name = name;
        IsAvailable = true;
        Created = DateTime.UtcNow;
    }

    public int Id { get; set; }

    public string Name { get; set; }

    public bool IsAvailable { get; set; }

    public ICollection<Lesson> Lessons { get; set; } = [];
}
