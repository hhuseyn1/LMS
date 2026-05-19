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
              <h2 style="color:#4f46e5;">İmtahan nəticəniz açıqlandı</h2>
              <p>Salam, <strong>{studentName}</strong>!</p>
              <p><strong>{examTitle}</strong> imtahanı üzrə qiymətiniz aşağıdakı kimidir:</p>
              <table style="border-collapse:collapse;width:100%;margin:16px 0;">
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Qiymət</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-size:1.4rem;font-weight:bold;color:#4f46e5;">{grade}</td>
                </tr>
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Səviyyə</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;">{category}</td>
                </tr>
                {(string.IsNullOrWhiteSpace(teacherNote) ? "" : $"""
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Müəllim qeydi</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;">{teacherNote}</td>
                </tr>
                """)}
              </table>
              <p style="color:#6b7280;font-size:0.875rem;">Bu məktub avtomatik göndərilmişdir.</p>
            </body></html>
            """;

        await SendAsync(toEmail, $"İmtahan nəticəsi: {examTitle}", body);
    }

    public async Task SendPaymentReminderAsync(
        string toEmail,
        string studentName,
        DateOnly dueDate,
        decimal amount,
        int daysLeft)
    {
        var subject = daysLeft == 1
            ? "Sabah ödəniş tarixi!"
            : $"{daysLeft} gün sonra ödəniş tarixi";

        var body = $"""
            <html><body style="font-family:Arial,sans-serif;max-width:600px;margin:auto;padding:24px;">
              <h2 style="color:#f59e0b;">Ödəniş xatırlatması</h2>
              <p>Salam, <strong>{studentName}</strong>!</p>
              <p>Aşağıdakı ödənişin tarixi yaxınlaşır:</p>
              <table style="border-collapse:collapse;width:100%;margin:16px 0;">
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Ödəniş tarixi</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;">{dueDate:dd.MM.yyyy}</td>
                </tr>
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Məbləğ</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-size:1.2rem;font-weight:bold;color:#f59e0b;">{amount:0.00} AZN</td>
                </tr>
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Qalan gün</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;">{daysLeft} gün</td>
                </tr>
              </table>
              <p>Zəhmət olmasa vaxtında ödəniş edin.</p>
              <p style="color:#6b7280;font-size:0.875rem;">Bu məktub avtomatik göndərilmişdir.</p>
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
              <h2 style="color:#dc2626;">Gecikmiş ödəniş bildirişi</h2>
              <p>Salam, <strong>{studentName}</strong>!</p>
              <p>Aşağıdakı ödənişiniz gecikib:</p>
              <table style="border-collapse:collapse;width:100%;margin:16px 0;">
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Ödəniş tarixi</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;">{dueDate:dd.MM.yyyy}</td>
                </tr>
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Məbləğ</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-size:1.2rem;font-weight:bold;color:#dc2626;">{amount:0.00} AZN</td>
                </tr>
                <tr>
                  <td style="padding:10px;border:1px solid #e5e7eb;font-weight:bold;">Gecikmiş gün</td>
                  <td style="padding:10px;border:1px solid #e5e7eb;color:#dc2626;font-weight:bold;">{daysOverdue} gün</td>
                </tr>
              </table>
              <p>Hesabınızın bloklanmaması üçün ödənişi mümkün qədər tez həyata keçirin.</p>
              <p style="color:#6b7280;font-size:0.875rem;">Bu məktub avtomatik göndərilmişdir.</p>
            </body></html>
            """;

        await SendAsync(toEmail, $"Gecikmiş ödəniş — {daysOverdue} gün", body);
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
        <= 5  => "Zəif",
        <= 8  => "Orta",
        <= 10 => "Yaxşı",
        _     => "Əla"
    };
}
