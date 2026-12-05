namespace LMS.Domain.Models.Requests;

public class UpdatePaymentPlanTypeRequest
{
    public string Name { get; set; } = null!;
    public int IntervalMonths { get; set; }
    public int TotalDurationMonths { get; set; }
    public decimal DiscountPercentage { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}
