using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class TeacherModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Name")]
    public string? Name { get; set; } 

    [JsonPropertyName("Surname")]
    public string? Surname { get; set; }

    [JsonPropertyName("Patronymic")]
    public string? Patronymic { get; set; }

    [JsonPropertyName("Email")]
    public string? Email { get; set; } 

    [JsonPropertyName("Password")]
    public string? Password { get; set; }

    [JsonPropertyName("PhoneNumber")]
    public string? PhoneNumber { get; set; }

    [JsonPropertyName("Created")]
    public DateTime Created { get; set; }

    // Display name "{Name} {Surname} {Patronymic}", skipping any null/empty parts.
    [JsonIgnore]
    public string FullName =>
        string.Join(" ", new[] { Name, Surname, Patronymic }.Where(part => !string.IsNullOrWhiteSpace(part)));
}