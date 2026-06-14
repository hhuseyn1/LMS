using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class CheckoutInstallmentsRequest
{
    [JsonPropertyName("InstallmentIds")]
    public List<Guid> InstallmentIds { get; set; } = [];
}
