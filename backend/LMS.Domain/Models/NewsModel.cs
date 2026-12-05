using LMS.Domain.Enums;
using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class NewsModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Title")]
    public string? Title { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("Banner")]
    public string? Banner { get; set; }

    [JsonPropertyName("NewsType")]
    public NewsTypes Type { get; set; }

    [JsonPropertyName("Created")]
    public DateTime Created { get; set; }
}