using LMS.Domain.Enums;
using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class MarketOrderModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("StudentId")]
    public Guid StudentId { get; set; }

    [JsonPropertyName("StudentName")]
    public string? StudentName { get; set; }

    [JsonPropertyName("GroupName")]
    public string? GroupName { get; set; }

    [JsonPropertyName("ItemId")]
    public Guid ItemId { get; set; }

    [JsonPropertyName("ItemName")]
    public string? ItemName { get; set; }

    [JsonPropertyName("ItemImageUrl")]
    public string? ItemImageUrl { get; set; }

    [JsonPropertyName("Price")]
    public int Price { get; set; }

    [JsonPropertyName("Status")]
    public MarketOrderStatus Status { get; set; }

    [JsonPropertyName("Created")]
    public DateTime Created { get; set; }

    [JsonPropertyName("ProcessedAt")]
    public DateTime? ProcessedAt { get; set; }
}
