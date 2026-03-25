using Microsoft.AspNetCore.Http;
using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class SubmitHomeworkRequest
{
    [JsonPropertyName("File")]
    public IFormFile? File { get; set; } 

    [JsonPropertyName("Note")]
    public string? Note { get; set; }
}