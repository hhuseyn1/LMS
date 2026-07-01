using LMS.Domain.Models;

namespace LMS.Admin.Models;

public class StudentTableItem(StudentModel student)
{
    public Guid Id { get; set; } = student.Id;
    public string? Name { get; set; } = student.Name;
    public string? Surname { get; set; } = student.Surname;
    public string? Patronymic { get; set; } = student.Patronymic;
    public string? PhoneNumber { get; set; } = student.PhoneNumber;
    public string? Group { get; set; } = student.GroupName;
    public string? Email { get; set; } = student.Email;
    public DateTime Created { get; set; } = student.Created;
    public bool IsFrozen { get; set; } = student.IsFrozen;
}