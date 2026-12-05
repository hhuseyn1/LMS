using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class PointsHistoryItemModel
{
    [JsonPropertyName("Source")]
    public string Source { get; set; } = null!;

    [JsonPropertyName("Label")]
    public string Label { get; set; } = null!;

    [JsonPropertyName("Points")]
    public int Points { get; set; }

    [JsonPropertyName("Date")]
    public DateTime Date { get; set; }
}
