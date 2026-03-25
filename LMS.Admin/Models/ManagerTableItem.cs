using LMS.Domain.Models;

namespace LMS.Admin.Models;

public class ManagerTableItem(ManagerModel manager)
{
    public Guid Id { get; set; } = manager.Id;

    public string? Name { get; set; } = manager.Name;

    public string? Surname { get; set; } = manager.Surname;

    public string? Patronymic { get; set; } = manager.Patronymic;

    public string? Email { get; set; } = manager.Email;

    public string? PhoneNumber { get; set; } = manager.PhoneNumber;

    public DateTime Created { get; set; } = manager.Created;
}