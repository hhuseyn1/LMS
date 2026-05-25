using LMS.Application.Interfaces;
using LMS.Infrastructure.Settings;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace LMS.Infrastructure.Services;

public class EmailService(IOptions<EmailSettings> options) : IEmailService
{
    private readonly EmailSettings _settings = options.Value;

    public async Task SendExamGradeNotificationAsync(
        string toEmail,
        string studentName,
        string examTitle,
        int grade,
        string? teacherNote)
    {
        var category = GetGradeCategory(grade);

        var body = $"""
            <html><body style="font-family:Arial,sans-serif;max-width:600px;margin:auto;padding:24px;">
              <h2 style="color:#4f46e5;">Your Exam Result Has Been Announced</h2>
              <p>Hello, <strong>{studentName}</strong>!</p>
              <p>Your grade for the <strong>{examTitle}</strong> exam is as follows:</p>
              <table style="border-collapse:collapse;width:100%;margin:16px 0;">
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Grade</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-size:1.4rem;font-weight:bold;color:#4f46e5;">{grade}</td>
                </tr>
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Level</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;">{category}</td>
                </tr>
                {(string.IsNullOrWhiteSpace(teacherNote) ? "" : $"""
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Teacher Note</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;">{teacherNote}</td>
                </tr>
                """)}
              </table>
              <p style="color:#6b7280;font-size:0.875rem;">This email was sent automatically.</p>
            </body></html>
            """;

        await SendAsync(toEmail, $"Exam Result: {examTitle}", body);
    }

    public async Task SendPaymentReminderAsync(
        string toEmail,
        string studentName,
        DateOnly dueDate,
        decimal amount,
        int daysLeft)
    {
        var subject = daysLeft == 1
            ? "Payment Due Tomorrow!"
            : $"Payment Due in {daysLeft} Days";

        var body = $"""
            <html><body style="font-family:Arial,sans-serif;max-width:600px;margin:auto;padding:24px;">
              <h2 style="color:#f59e0b;">Payment Reminder</h2>
              <p>Hello, <strong>{studentName}</strong>!</p>
              <p>The following payment is coming up:</p>
              <table style="border-collapse:collapse;width:100%;margin:16px 0;">
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Due Date</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;">{dueDate:dd.MM.yyyy}</td>
                </tr>
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Amount</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-size:1.2rem;font-weight:bold;color:#f59e0b;">{amount:0.00} AZN</td>
                </tr>
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Days Remaining</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;">{daysLeft} days</td>
                </tr>
              </table>
              <p>Please make your payment on time.</p>
              <p style="color:#6b7280;font-size:0.875rem;">This email was sent automatically.</p>
            </body></html>
            """;

        await SendAsync(toEmail, subject, body);
    }

    public async Task SendPaymentOverdueAsync(
        string toEmail,
        string studentName,
        DateOnly dueDate,
        decimal amount,
        int daysOverdue)
    {
        var body = $"""
            <html><body style="font-family:Arial,sans-serif;max-width:600px;margin:auto;padding:24px;">
              <h2 style="color:#dc2626;">Overdue Payment Notice</h2>
              <p>Hello, <strong>{studentName}</strong>!</p>
              <p>The following payment is overdue:</p>
              <table style="border-collapse:collapse;width:100%;margin:16px 0;">
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Due Date</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;">{dueDate:dd.MM.yyyy}</td>
                </tr>
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Amount</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-size:1.2rem;font-weight:bold;color:#dc2626;">{amount:0.00} AZN</td>
                </tr>
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Days Overdue</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;color:#dc2626;font-weight:bold;">{daysOverdue} days</td>
                </tr>
              </table>
              <p>Please complete the payment as soon as possible to avoid account suspension.</p>
              <p style="color:#6b7280;font-size:0.875rem;">This email was sent automatically.</p>
            </body></html>
            """;

        await SendAsync(toEmail, $"Overdue Payment — {daysOverdue} Days", body);
    }

    public async Task SendLowRatingNotificationAsync(string toEmail, string teacherName, int stars)
    {
        var body = $"""
            <html><body style="font-family:Arial,sans-serif;max-width:600px;margin:auto;padding:24px;">
              <h2 style="color:#dc3545;">Anonymous Student Feedback</h2>
              <p>Hello, <strong>{teacherName}</strong>!</p>
              <p>A student has left an anonymous review after one of your recent lessons:</p>
              <table style="border-collapse:collapse;width:100%;margin:16px 0;">
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Rating</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;">{stars} / 5 stars</td>
                </tr>
              </table>
              <p>We encourage you to reflect on your recent lessons and consider how you can improve the student experience.</p>
              <p style="color:#6b7280;font-size:0.875rem;">This review is anonymous. This email was sent automatically.</p>
            </body></html>
            """;

        await SendAsync(toEmail, "Anonymous Student Review — Action May Be Needed", body);
    }

    private async Task SendAsync(string toEmail, string subject, string body)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = body };

        using var client = new SmtpClient();
        await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(_settings.SenderEmail, _settings.SenderPassword);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }

    private static string GetGradeCategory(int grade) => grade switch
    {
        <= 5  => "Poor",
        <= 8  => "Average",
        <= 10 => "Good",
        _     => "Excellent"
    };
}
