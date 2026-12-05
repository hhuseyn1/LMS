using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

public abstract class User : BaseEntity
{
    protected User()
    {
        Sessions = [];
        Name = null!;
        Surname = null!;
        Email = null!;
        Password = null!;
    }

    protected User(string name, string surname, string email, string password) : this()
    {
        Name = name;
        Surname = surname;
        Email = email;
        Password = password;
        Created = DateTime.UtcNow;
    }

    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Surname { get; set; }
    public string? Patronymic { get; set; }
    public string Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? PhotoUrl { get; set; }
    public string Password { get; set; }
    public Roles Role { get; protected set; }
    public DateTime? Disabled { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<Session> Sessions { get; set; }
}
