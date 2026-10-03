using LMS.Domain.Enums;
using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class UpdateMarketOrderStatusRequest
{
    [JsonPropertyName("Status")]
    public MarketOrderStatus? Status { get; set; }
}
