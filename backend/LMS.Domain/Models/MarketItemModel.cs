using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class MarketItemModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Name")]
    public string? Name { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("ImageUrl")]
    public string? ImageUrl { get; set; }

    [JsonPropertyName("Price")]
    public int Price { get; set; }

    [JsonPropertyName("Stock")]
    public int? Stock { get; set; }

    [JsonPropertyName("IsActive")]
    public bool IsActive { get; set; }

    [JsonPropertyName("Created")]
    public DateTime Created { get; set; }
}
