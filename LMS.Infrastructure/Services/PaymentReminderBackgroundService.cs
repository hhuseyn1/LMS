using LMS.Application.Interfaces;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LMS.Infrastructure.Services;

public class PaymentReminderBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<PaymentReminderBackgroundService> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<PaymentReminderBackgroundService> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            var nextRun = now.Date.AddDays(1).AddHours(8);
            var delay = nextRun - now;
            if (delay < TimeSpan.Zero) delay = TimeSpan.Zero;

            await Task.Delay(delay, stoppingToken);

            if (stoppingToken.IsCancellationRequested) break;

            try
            {
                await RunAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred during the payment reminder job.");
            }
        }
    }

    private async Task RunAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var email = scope.ServiceProvider.GetRequiredService<IEmailService>();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var installments = await context.PaymentInstallments
            .Include(i => i.PaymentSchedule)
            .ThenInclude(ps => ps.Student)
            .Where(i => i.PaidAt == null)
            .ToListAsync(ct);

        foreach (var installment in installments)
        {
            var student = installment.PaymentSchedule.Student;
            var daysUntilDue = installment.DueDate.DayNumber - today.DayNumber;
            var daysOverdue = today.DayNumber - installment.DueDate.DayNumber;

            try
            {
                if (daysUntilDue == 7 && !installment.ReminderSentWeek)
                {
                    await email.SendPaymentReminderAsync(student.Email, $"{student.Name} {student.Surname}", installment.DueDate, installment.Amount, 7);
                    installment.ReminderSentWeek = true;
                }
                else if (daysUntilDue == 1 && !installment.ReminderSentDay)
                {
                    await email.SendPaymentReminderAsync(student.Email, $"{student.Name} {student.Surname}", installment.DueDate, installment.Amount, 1);
                    installment.ReminderSentDay = true;
                }
                else if (daysOverdue > 0)
                {
                    var lastSent = installment.OverdueReminderSentAt;
                    var shouldSend = lastSent is null || (DateTime.UtcNow - lastSent.Value).TotalDays >= 3;

                    if (shouldSend)
                    {
                        await email.SendPaymentOverdueAsync(student.Email, $"{student.Name} {student.Surname}", installment.DueDate, installment.Amount, daysOverdue);
                        installment.OverdueReminderSentAt = DateTime.UtcNow;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email for installment {InstallmentId}.", installment.Id);
            }
        }

        await context.SaveChangesAsync(ct);
    }
}
