namespace LMS.Domain.Models.Requests;

public class CreateCouponRequest
{
    public string Code { get; set; } = null!;
    public decimal DiscountPercentage { get; set; }
    public int? MaxUsages { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }
}
