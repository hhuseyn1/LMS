using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class UpdateStudentRequest
{
    [JsonPropertyName("Name")]
    public string? Name { get; set; } 

    [JsonPropertyName("Surname")]
    public string? Surname { get; set; } 

    [JsonPropertyName("Patronymic")]
    public string? Patronymic { get; set; } 

    [JsonPropertyName("PhoneNumber")]
    public string? PhoneNumber { get; set; }
}