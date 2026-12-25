using LMS.Application.Constants;
using LMS.Application.Interfaces;
using LMS.Application.Models;
using LMS.Infrastructure.Settings;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace LMS.Infrastructure.Services;

public class EmailService(IOptions<EmailSettings> options, ILogger<EmailService> logger) : IEmailService
{
    private readonly EmailSettings _settings = options.Value;
    private readonly ILogger<EmailService> _logger = logger;

    private static string Html(string? value) => System.Net.WebUtility.HtmlEncode(value ?? string.Empty);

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
              <p>Hello, <strong>{Html(studentName)}</strong>!</p>
              <p>Your grade for the <strong>{Html(examTitle)}</strong> exam is as follows:</p>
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
                  <td style="padding:10px;border:1px solid #e5e7eb;">{Html(teacherNote)}</td>
                </tr>
                """)}
              </table>
              <p style="color:#6b7280;font-size:0.875rem;">This email was sent automatically.</p>
            </body></html>
            """;

        await SendAsync(toEmail, $"Exam Result: {examTitle}", body);
    }

    public EmailMessage BuildPaymentReminder(
        string toEmail,
        string studentName,
        DateOnly dueDate,
        decimal amount,
        int daysLeft)
    {
        var subject = daysLeft switch
        {
            0 => "Payment Due Today!",
            1 => "Payment Due Tomorrow!",
            _ => $"Payment Due in {daysLeft} Days"
        };

        var daysRemainingText = daysLeft switch
        {
            0 => "Due today",
            1 => "1 day",
            _ => $"{daysLeft} days"
        };

        var body = $"""
            <html><body style="font-family:Arial,sans-serif;max-width:600px;margin:auto;padding:24px;">
              <h2 style="color:#f59e0b;">Payment Reminder</h2>
              <p>Hello, <strong>{Html(studentName)}</strong>!</p>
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
                  <td style="padding:10px;border:1px solid #e5e7eb;">{daysRemainingText}</td>
                </tr>
              </table>
              <p>Please make your payment on time.</p>
              <p style="color:#6b7280;font-size:0.875rem;">This email was sent automatically.</p>
            </body></html>
            """;

        return new EmailMessage(toEmail, subject, body);
    }

    public EmailMessage BuildPaymentOverdue(
        string toEmail,
        string studentName,
        DateOnly dueDate,
        decimal amount,
        int daysOverdue)
    {
        var freezeWarning = daysOverdue >= 7
            ? $"<p style=\"color:#dc2626;font-weight:bold;\">Your account will be frozen if this payment is more than {AppConstants.FreezeOverdueDays} days overdue, which will block access until it is settled.</p>"
            : "";

        var body = $"""
            <html><body style="font-family:Arial,sans-serif;max-width:600px;margin:auto;padding:24px;">
              <h2 style="color:#dc2626;">Overdue Payment Notice</h2>
              <p>Hello, <strong>{Html(studentName)}</strong>!</p>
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
              {freezeWarning}
              <p style="color:#6b7280;font-size:0.875rem;">This email was sent automatically.</p>
            </body></html>
            """;

        return new EmailMessage(toEmail, $"Overdue Payment — {daysOverdue} Days", body);
    }

    public EmailMessage BuildAccountFrozen(string toEmail, string studentName)
    {
        var body = $"""
            <html><body style="font-family:Arial,sans-serif;max-width:600px;margin:auto;padding:24px;">
              <h2 style="color:#dc2626;">Account Frozen</h2>
              <p>Hello, <strong>{Html(studentName)}</strong>!</p>
              <p>Your account has been <strong>frozen</strong> because a payment is more than {AppConstants.FreezeOverdueDays} days overdue.</p>
              <p>While frozen, you will not be able to sign in and your attendance cannot be recorded normally. Your account is unfrozen automatically once the overdue balance is paid.</p>
              <p>Please settle your outstanding balance or contact the office for assistance.</p>
              <p style="color:#6b7280;font-size:0.875rem;">This email was sent automatically.</p>
            </body></html>
            """;

        return new EmailMessage(toEmail, "Your account has been frozen", body);
    }

    public async Task<IReadOnlyList<EmailMessage>> SendBatchAsync(IEnumerable<EmailMessage> messages, CancellationToken ct = default)
    {
        var batch = messages as ICollection<EmailMessage> ?? messages.ToList();
        if (batch.Count == 0)
            return [];

        var sent = new List<EmailMessage>(batch.Count);

        using var client = new SmtpClient();
        await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, SecureSocketOptions.StartTls, ct);
        await client.AuthenticateAsync(_settings.SenderEmail, _settings.SenderPassword, ct);

        foreach (var message in batch)
        {
            try
            {
                await client.SendAsync(BuildMimeMessage(message), ct);
                sent.Add(message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {Email}", message.To);

            }
        }

        try
        {
            await client.DisconnectAsync(true, ct);
        }
        catch (Exception ex)
        {
            // The messages are already accepted; a failed goodbye must not hide that from the caller.
            _logger.LogWarning(ex, "Failed to close the mail connection cleanly.");
        }

        return sent;
    }

    public async Task SendLowRatingNotificationAsync(string toEmail, string teacherName, int stars)
    {
        var body = $"""
            <html><body style="font-family:Arial,sans-serif;max-width:600px;margin:auto;padding:24px;">
              <h2 style="color:#dc3545;">Anonymous Student Feedback</h2>
              <p>Hello, <strong>{Html(teacherName)}</strong>!</p>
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
        using var client = new SmtpClient();
        await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(_settings.SenderEmail, _settings.SenderPassword);
        await client.SendAsync(BuildMimeMessage(new EmailMessage(toEmail, subject, body)));
        await client.DisconnectAsync(true);
    }

    private MimeMessage BuildMimeMessage(EmailMessage message)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;
        mime.Body = new TextPart("html") { Text = message.Body };
        return mime;
    }

    private static string GetGradeCategory(int grade) => grade switch
    {
        <= 5  => "Poor",
        <= 8  => "Average",
        <= 10 => "Good",
        _     => "Excellent"
    };
}
