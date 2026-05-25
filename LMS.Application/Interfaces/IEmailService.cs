namespace LMS.Application.Interfaces;

public interface IEmailService
{
    Task SendExamGradeNotificationAsync(
        string toEmail,
        string studentName,
        string examTitle,
        int grade,
        string? teacherNote);

    Task SendPaymentReminderAsync(
        string toEmail,
        string studentName,
        DateOnly dueDate,
        decimal amount,
        int daysLeft);

    Task SendPaymentOverdueAsync(
        string toEmail,
        string studentName,
        DateOnly dueDate,
        decimal amount,
        int daysOverdue);

    Task SendLowRatingNotificationAsync(string toEmail, string teacherName, int stars);
}
