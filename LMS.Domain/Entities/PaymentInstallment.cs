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
    public string? StripeSessionId { get; set; }
    public bool ReminderSentWeek { get; set; }
    public bool ReminderSentDay { get; set; }
    public DateTime? OverdueReminderSentAt { get; set; }

    // Set when an unpaid installment is cancelled as part of an Admin/Manager override
    // (e.g. deleting a student with outstanding payments). Audit-only fields.
    public DateTime? CancelledAt { get; set; }
    public Guid? CancelledById { get; set; }
    public string? CancelReason { get; set; }
}
