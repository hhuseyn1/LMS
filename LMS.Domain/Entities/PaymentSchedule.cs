namespace LMS.Domain.Entities;

public class PaymentSchedule : BaseEntity
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public string? Description { get; set; }
    public Guid CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;
    public ICollection<PaymentInstallment> Installments { get; set; } = [];

    public Guid? PaymentPlanTypeId { get; set; }
    public PaymentPlanType? PaymentPlanType { get; set; }
    public decimal? BaseCoursePrice { get; set; }
    public decimal? CouponDiscountPct { get; set; }
    public string? CouponCode { get; set; }
}
