using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

public class Admin : User
{
    public Admin(string name, string surname, string email, string password) : base(name, surname, email, password)
    {
        Role = Roles.Admin;
        Created = DateTime.UtcNow;
    }
}