using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class SetUserDisabledRequest
{
    [JsonPropertyName("Disabled")]
    public bool? Disabled { get; set; }
}
