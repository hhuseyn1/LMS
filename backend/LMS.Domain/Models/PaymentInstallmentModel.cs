using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class PaymentInstallmentModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("DueDate")]
    public DateOnly DueDate { get; set; }

    [JsonPropertyName("Amount")]
    public decimal Amount { get; set; }

    [JsonPropertyName("Label")]
    public string? Label { get; set; }

    [JsonPropertyName("IsPaid")]
    public bool IsPaid { get; set; }

    [JsonPropertyName("PaidAt")]
    public DateTime? PaidAt { get; set; }

    [JsonPropertyName("PaymentNote")]
    public string? PaymentNote { get; set; }

    [JsonPropertyName("DaysOverdue")]
    public int DaysOverdue { get; set; }
}
