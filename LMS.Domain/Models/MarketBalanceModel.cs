using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class MarketBalanceModel
{
    [JsonPropertyName("Earned")]
    public int Earned { get; set; }

    [JsonPropertyName("Spent")]
    public int Spent { get; set; }

    [JsonPropertyName("Balance")]
    public int Balance { get; set; }
}
