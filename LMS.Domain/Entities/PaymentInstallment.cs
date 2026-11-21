namespace LMS.Domain.Entities;

public class PaymentInstallment : BaseEntity
{
    public Guid Id { get; set; }
    public Guid PaymentScheduleId { get; set; }
    public PaymentSchedule PaymentSchedule { get; set; } = null!;
    public DateOnly DueDate { get; set; }
    public decimal Amount { get; set; }
    public string? Label { get; set; }
    public DateTime? PaidAt { get; set; }
    public Guid? PaidById { get; set; }
    public string? PaymentNote { get; set; }

    public DateTime? CancelledAt { get; set; }
    public Guid? CancelledById { get; set; }
    public string? CancelReason { get; set; }
}
