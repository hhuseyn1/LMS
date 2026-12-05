using System.Text.Json.Serialization;

namespace LMS.Domain.Models;

public class OverdueStudentModel
{
    [JsonPropertyName("StudentId")]
    public Guid StudentId { get; set; }

    [JsonPropertyName("FullName")]
    public string? FullName { get; set; }

    [JsonPropertyName("GroupName")]
    public string? GroupName { get; set; }

    [JsonPropertyName("Email")]
    public string? Email { get; set; }

    [JsonPropertyName("DaysOverdue")]
    public int DaysOverdue { get; set; }

    [JsonPropertyName("OverdueInstallments")]
    public int OverdueInstallments { get; set; }

    [JsonPropertyName("OverdueAmount")]
    public decimal OverdueAmount { get; set; }

    [JsonPropertyName("IsFrozen")]
    public bool IsFrozen { get; set; }
}
