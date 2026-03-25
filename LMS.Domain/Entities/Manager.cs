using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

public class Manager : User
{
    public Manager(string name, string surname, string email, string password) : base(name, surname, email, password)
    {
        Role = Roles.Manager;
        Created = DateTime.UtcNow;
    }
}