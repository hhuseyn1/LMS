using System.Text.Json.Serialization;

namespace LMS.Domain.Models.Requests;

public class UpdateSubstituteTeacherRequest
{
    [JsonPropertyName("SubstituteTeacherId")]
    public Guid? SubstituteTeacherId { get; set; }
}
