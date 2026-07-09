namespace LMS.Domain.Models.Requests;

public class CreateScheduleFromPlanRequest
{
    public Guid PaymentPlanTypeId { get; set; }
    public decimal? BaseCoursePrice { get; set; }
    public DateOnly StartDate { get; set; }
    public int? OverrideDurationMonths { get; set; }
    public decimal? DiscountPercentage { get; set; }
    public string? Description { get; set; }
}
