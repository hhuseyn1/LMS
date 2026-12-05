using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class PaymentScheduleModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("CreatedAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("Installments")]
    public PaymentInstallmentModel[] Installments { get; set; } = [];
}
