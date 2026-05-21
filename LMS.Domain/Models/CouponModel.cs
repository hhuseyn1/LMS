using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class CouponModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Code")]
    public string Code { get; set; } = null!;

    [JsonPropertyName("DiscountPercentage")]
    public decimal DiscountPercentage { get; set; }

    [JsonPropertyName("MaxUsages")]
    public int? MaxUsages { get; set; }

    [JsonPropertyName("CurrentUsages")]
    public int CurrentUsages { get; set; }

    [JsonPropertyName("ValidFrom")]
    public DateTime? ValidFrom { get; set; }

    [JsonPropertyName("ValidTo")]
    public DateTime? ValidTo { get; set; }

    [JsonPropertyName("IsActive")]
    public bool IsActive { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("CreatedAt")]
    public DateTime CreatedAt { get; set; }
}
