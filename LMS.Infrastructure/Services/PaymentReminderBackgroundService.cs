using LMS.Application.Interfaces;
using LMS.Application.Models;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Data;
using System.Data.Common;

namespace LMS.Infrastructure.Services;

public class PaymentReminderBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<PaymentReminderBackgroundService> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<PaymentReminderBackgroundService> _logger = logger;

    // Arbitrary fixed key identifying this job's PostgreSQL advisory lock.
    private const long ReminderJobLockKey = 845_921;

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

        // Keep one open connection for the whole run so the session-scoped advisory
        // lock (and EF queries below) share it.
        var connection = context.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere)
            await connection.OpenAsync(ct);

        try
        {
            if (!await TryAcquireAdvisoryLockAsync(connection, ct))
            {
                _logger.LogInformation("Reminder job: lock not acquired, skipping this run.");
                return;
            }

            try
            {
                await ProcessRemindersAsync(context, email, ct);
            }
            finally
            {
                await ReleaseAdvisoryLockAsync(connection, ct);
            }
        }
        finally
        {
            if (openedHere)
                await connection.CloseAsync();
        }
    }

    private static async Task ProcessRemindersAsync(ApplicationDbContext context, IEmailService email, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var in7 = today.AddDays(7);
        var in1 = today.AddDays(1);
        var threeDaysAgo = DateTime.UtcNow.AddDays(-3);

        // Prefilter in SQL: only installments that actually trigger a reminder today.
        var actionable = await context.PaymentInstallments
            .Include(i => i.PaymentSchedule)
                .ThenInclude(ps => ps.Student)
            .Where(i => i.PaidAt == null && (
                (i.DueDate == in7 && !i.ReminderSentWeek) ||
                (i.DueDate == in1 && !i.ReminderSentDay) ||
                (i.DueDate < today &&
                    (i.OverdueReminderSentAt == null || i.OverdueReminderSentAt <= threeDaysAgo))))
            .ToListAsync(ct);

        var messages = new List<EmailMessage>(actionable.Count);

        foreach (var installment in actionable)
        {
            var student = installment.PaymentSchedule.Student;
            var name = $"{student.Name} {student.Surname}";

            if (installment.DueDate == in7 && !installment.ReminderSentWeek)
            {
                messages.Add(email.BuildPaymentReminder(student.Email, name, installment.DueDate, installment.Amount, 7));
                installment.ReminderSentWeek = true;
            }
            else if (installment.DueDate == in1 && !installment.ReminderSentDay)
            {
                messages.Add(email.BuildPaymentReminder(student.Email, name, installment.DueDate, installment.Amount, 1));
                installment.ReminderSentDay = true;
            }
            else if (installment.DueDate < today)
            {
                var daysOverdue = today.DayNumber - installment.DueDate.DayNumber;
                messages.Add(email.BuildPaymentOverdue(student.Email, name, installment.DueDate, installment.Amount, daysOverdue));
                installment.OverdueReminderSentAt = DateTime.UtcNow;
            }
        }

        if (messages.Count > 0)
            await email.SendBatchAsync(messages, ct);

        await context.SaveChangesAsync(ct);
    }

    private static async Task<bool> TryAcquireAdvisoryLockAsync(DbConnection connection, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT pg_try_advisory_lock(@key)";
        AddKeyParameter(command);
        var result = await command.ExecuteScalarAsync(ct);
        return result is bool acquired && acquired;
    }

    private static async Task ReleaseAdvisoryLockAsync(DbConnection connection, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT pg_advisory_unlock(@key)";
        AddKeyParameter(command);
        await command.ExecuteScalarAsync(ct);
    }

    private static void AddKeyParameter(DbCommand command)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = "key";
        parameter.Value = ReminderJobLockKey;
        command.Parameters.Add(parameter);
    }
}
