using LMS.Domain.Enums;
using LMS.Domain.Models;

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
        Created = DateTime.UtcNow.AddHours(Localization.TimeZoneOffsetHours);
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
    public ICollection<Session> Sessions { get; set; }
}
