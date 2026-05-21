namespace LMS.Domain.Entities;

public class Coupon : BaseEntity
{
    public Guid Id { get; set; }
    public string Code { get; set; } = null!;
    public decimal DiscountPercentage { get; set; }
    public int? MaxUsages { get; set; }
    public int CurrentUsages { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}
