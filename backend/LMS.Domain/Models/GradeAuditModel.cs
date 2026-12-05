using LMS.Domain.Enums;
using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class GradeAuditModel
{
    [JsonPropertyName("Id")]
    public Guid Id { get; set; }

    [JsonPropertyName("Kind")]
    public GradeAuditKind Kind { get; set; }

    [JsonPropertyName("TargetId")]
    public Guid TargetId { get; set; }

    [JsonPropertyName("ChangedById")]
    public Guid? ChangedById { get; set; }

    [JsonPropertyName("OldValue")]
    public int? OldValue { get; set; }

    [JsonPropertyName("NewValue")]
    public int? NewValue { get; set; }

    [JsonPropertyName("Reason")]
    public string? Reason { get; set; }

    [JsonPropertyName("Created")]
    public DateTime Created { get; set; }
}
