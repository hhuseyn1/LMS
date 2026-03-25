using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class RoomModel
{
    [JsonPropertyName("Id")]
    public int Id { get; set; }

    [JsonPropertyName("Name")]
    public string? Name { get; set; }
    
    [JsonPropertyName("IsAvailable")]
    public bool IsAvailable { get; set; }

    [JsonPropertyName("Created")]
    public DateTime Created { get; set; }
}
