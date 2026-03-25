namespace LMS.Domain.Models.Requests;

public class RegisterStudentRequest : RegisterRequestBase
{
    public Guid GroupId { get; set; }
}