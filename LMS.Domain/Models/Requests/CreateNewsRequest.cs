using LMS.Domain.Enums;
using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class CreateNewsRequest
{
    [JsonPropertyName("Title")]
    public string? Title { get; set; } 

    [JsonPropertyName("Type")]
    public NewsTypes? Type { get; set; } 

    [JsonPropertyName("Description")]
    public string? Description { get; set; } 

    [JsonPropertyName("Banner")]
    public string? Banner { get; set; } 
}