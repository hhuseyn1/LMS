using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

public class Teacher : User
{
    public Teacher(string name, string surname, string email, string password) : base(name, surname, email, password)
    {
        Role = Roles.Teacher;
        MyGroups = [];
        GradedExamSubmissions = [];
    }

    public ICollection<Group> MyGroups { get; set; }
    public ICollection<ExamSubmission> GradedExamSubmissions { get; set; }
}
