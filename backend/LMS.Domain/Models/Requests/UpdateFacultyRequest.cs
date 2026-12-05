using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class UpdateFacultyRequest
{
    [JsonPropertyName("Name")]
    public string? Name { get; set; }

    [JsonPropertyName("BasePrice")]
    public decimal? BasePrice { get; set; }
}
