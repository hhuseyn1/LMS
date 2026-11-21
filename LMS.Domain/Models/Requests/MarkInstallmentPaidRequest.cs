using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class MarkInstallmentPaidRequest
{
    /// <summary>Day the money was received (local date). Defaults to today.</summary>
    [JsonPropertyName("PaidOn")]
    public DateOnly? PaidOn { get; set; }

    /// <summary>Optional receipt number, payment method or other note.</summary>
    [JsonPropertyName("Note")]
    public string? Note { get; set; }
}
