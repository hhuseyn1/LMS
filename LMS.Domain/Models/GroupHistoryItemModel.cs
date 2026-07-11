using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class GroupHistoryItemModel
{
    [JsonPropertyName("GroupId")]
    public Guid? GroupId { get; set; }

    [JsonPropertyName("GroupName")]
    public string? GroupName { get; set; }

    [JsonPropertyName("JoinedAt")]
    public DateTime JoinedAt { get; set; }

    [JsonPropertyName("LeftAt")]
    public DateTime? LeftAt { get; set; }
}
