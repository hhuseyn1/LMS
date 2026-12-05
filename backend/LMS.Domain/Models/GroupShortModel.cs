using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class GroupShortModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Name")]
    public string? Name { get; set; }
}