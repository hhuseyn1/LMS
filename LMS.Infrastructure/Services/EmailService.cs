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

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = $"İmtahan nəticəsi: {examTitle}";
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
