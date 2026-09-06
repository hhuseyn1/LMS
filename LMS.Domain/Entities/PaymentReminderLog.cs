using LMS.Domain.Enums;

namespace LMS.Domain.Entities;

public class PaymentReminderLog : BaseEntity
{
    public Guid Id { get; set; }
    public Guid PaymentInstallmentId { get; set; }
    public PaymentInstallment PaymentInstallment { get; set; } = null!;
    public PaymentReminderType ReminderType { get; set; }
    public DateTime SentAt { get; set; }
}
