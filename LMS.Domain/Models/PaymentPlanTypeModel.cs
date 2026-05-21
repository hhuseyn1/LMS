using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class PaymentPlanTypeModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Name")]
    public string Name { get; set; } = null!;

    [JsonPropertyName("IntervalMonths")]
    public int IntervalMonths { get; set; }

    [JsonPropertyName("TotalDurationMonths")]
    public int TotalDurationMonths { get; set; }

    [JsonPropertyName("DiscountPercentage")]
    public decimal DiscountPercentage { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("IsActive")]
    public bool IsActive { get; set; }

    [JsonPropertyName("CreatedAt")]
    public DateTime CreatedAt { get; set; }
}
