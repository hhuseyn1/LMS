using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class CreateStudentRequest
{
    [JsonPropertyName("Name")]
    public string? Name { get; set; }

    [JsonPropertyName("Surname")]
    public string? Surname { get; set; } 

    [JsonPropertyName("Email")]
    public string? Email { get; set; }

    [JsonPropertyName("Password")]
    public string? Password { get; set; }

    [JsonPropertyName("Patronymic")]
    public string? Patronymic { get; set; }

    [JsonPropertyName("PhoneNumber")]
    public string? PhoneNumber { get; set; }

    [JsonPropertyName("GroupId")]
    public Guid? GroupId { get; set; }

    [JsonPropertyName("PaymentPlanTypeId")]
    public Guid PaymentPlanTypeId { get; set; }
}