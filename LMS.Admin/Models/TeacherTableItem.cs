using LMS.Domain.Models;

namespace LMS.Admin.Models;

public class TeacherTableItem(TeacherModel teacher)
{
    public Guid Id { get; set; } = teacher.Id;
    public string? Name { get; set; } = teacher.Name;
    public string? Surname { get; set; } = teacher.Surname;
    public string? Patronymic { get; set; } = teacher.Patronymic;
    public string? PhoneNumber { get; set; } = teacher.PhoneNumber;
    public string? Email { get; set; } = teacher.Email;
    public DateTime Created { get; set; } = teacher.Created;
}