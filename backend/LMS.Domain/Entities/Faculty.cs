namespace LMS.Domain.Entities;

public class Faculty : BaseEntity
{
    public Faculty()
    {
        Name = null!;
        Groups = [];
    }

    public Faculty(string name) : this()
    {
        Name = name;
        Created = DateTime.UtcNow;
    }

    public Guid Id { get; set; }
    public string Name { get; set; }
    public decimal? BasePrice { get; set; }

    public ICollection<Group> Groups { get; set; }
}
