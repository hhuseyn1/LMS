using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class AssignSubstituteRequest
{
    [JsonPropertyName("SubstituteTeacherId")]
    public Guid? SubstituteTeacherId { get; set; }
}
