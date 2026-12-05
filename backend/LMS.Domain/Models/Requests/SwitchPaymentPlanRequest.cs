namespace LMS.Domain.Models.Requests;

public class SwitchPaymentPlanRequest
{
    public Guid NewPaymentPlanTypeId { get; set; }
    public DateOnly NewStartDate { get; set; }
    public decimal? DiscountPercentage { get; set; }
    public string? Reason { get; set; }
}
