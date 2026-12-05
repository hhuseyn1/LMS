using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class FacultyModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Name")]
    public string Name { get; set; } = null!;

    [JsonPropertyName("BasePrice")]
    public decimal? BasePrice { get; set; }

    [JsonPropertyName("GroupCount")]
    public int GroupCount { get; set; }

    [JsonPropertyName("Created")]
    public DateTime Created { get; set; }
}
