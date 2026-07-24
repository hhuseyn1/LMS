using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class Page<T>
{
    [JsonPropertyName("Items")]
    public IEnumerable<T> Items { get; set; } = [];

    // Total matching rows across all pages, not just this page's Items.Count().
    [JsonPropertyName("Count")]
    public int Count { get; set; }

    // True when Skip + Items.Count() < Count, i.e. more rows exist beyond this page.
    // Not yet populated by every Page<T>-returning endpoint; defaults to false until
    // a given endpoint sets it explicitly.
    [JsonPropertyName("HasMore")]
    public bool HasMore { get; set; }
}