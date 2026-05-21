namespace LMS.Domain.Entities;

public class PaymentPlanType : BaseEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public int IntervalMonths { get; set; }
    public int TotalDurationMonths { get; set; }
    public decimal DiscountPercentage { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
