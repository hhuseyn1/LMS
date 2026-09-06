using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class Page<T>
{
    [JsonPropertyName("Items")]
    public IEnumerable<T> Items { get; set; } = [];

    [JsonPropertyName("Count")]
    public int Count { get; set; }

    [JsonPropertyName("HasMore")]
    public bool HasMore { get; set; }
}