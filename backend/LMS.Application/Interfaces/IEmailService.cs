using LMS.Application.Models;

namespace LMS.Application.Interfaces;

public interface IEmailService
{
    Task SendExamGradeNotificationAsync(
        string toEmail,
        string studentName,
        string examTitle,
        int grade,
        string? teacherNote);

    EmailMessage BuildPaymentReminder(
        string toEmail,
        string studentName,
        DateOnly dueDate,
        decimal amount,
        int daysLeft);

    EmailMessage BuildPaymentOverdue(
        string toEmail,
        string studentName,
        DateOnly dueDate,
        decimal amount,
        int daysOverdue);

    EmailMessage BuildAccountFrozen(string toEmail, string studentName);

    /// <summary>Sends the messages over one connection and returns those the mail server accepted.</summary>
    Task<IReadOnlyList<EmailMessage>> SendBatchAsync(IEnumerable<EmailMessage> messages, CancellationToken ct = default);

    Task SendLowRatingNotificationAsync(string toEmail, string teacherName, int stars);
}
