using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class UpdateTeacherProfileRequest
{
    [JsonPropertyName("Patronymic")]
    public string? Patronymic { get; set; }

    [JsonPropertyName("PhoneNumber")]
    public string? PhoneNumber { get; set; }
}
