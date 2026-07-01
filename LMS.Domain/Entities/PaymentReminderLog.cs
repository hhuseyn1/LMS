using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

/// <summary>
/// One row per reminder email actually queued for an installment. The unique
/// (PaymentInstallmentId, ReminderType) index makes the daily job idempotent —
/// re-runs never re-send the same reminder.
/// </summary>
public class PaymentReminderLog : BaseEntity
{
    public Guid Id { get; set; }
    public Guid PaymentInstallmentId { get; set; }
    public PaymentInstallment PaymentInstallment { get; set; } = null!;
    public PaymentReminderType ReminderType { get; set; }
    public DateTime SentAt { get; set; }
}
