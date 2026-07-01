using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Application.Models;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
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
            // Run daily at 08:00 Baku time (UTC+4). Baku is a fixed offset, so the
            // wall-clock delta equals the UTC delta.
            var bakuNow = BakuTimeConverter.Now;
            var nextRun = bakuNow.Date.AddHours(8);
            if (nextRun <= bakuNow)
                nextRun = nextRun.AddDays(1);

            var delay = nextRun - bakuNow;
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
        var paymentService = scope.ServiceProvider.GetRequiredService<IPaymentService>();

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
                // Reminder stage is isolated so a failure here never prevents the freeze
                // policy from running (reminder logs are persisted before emails are sent).
                try
                {
                    await ProcessRemindersAsync(context, email, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Payment reminder stage failed; continuing to the freeze policy.");
                }

                // The overdue freeze/unfreeze policy runs unconditionally in the same locked run.
                await paymentService.ApplyOverdueFreezePolicyAsync(ct);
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

    private async Task ProcessRemindersAsync(ApplicationDbContext context, IEmailService email, CancellationToken ct)
    {
        var today = BakuTimeConverter.Today;

        // The five discrete trigger dates: 3 days before due, on the due date,
        // and 1 / 3 / 7 days overdue.
        var targetDates = new[]
        {
            today.AddDays(3),
            today,
            today.AddDays(-1),
            today.AddDays(-3),
            today.AddDays(-7)
        };

        var actionable = await context.PaymentInstallments
            .Include(i => i.PaymentSchedule)
                .ThenInclude(ps => ps.Student)
            .Where(i => i.PaidAt == null && i.CancelledAt == null && targetDates.Contains(i.DueDate))
            .ToListAsync(ct);

        if (actionable.Count == 0)
            return;

        // Dedup against the reminder log: never re-send the same (installment, type).
        var ids = actionable.Select(i => i.Id).ToList();
        var alreadySent = (await context.PaymentReminderLogs
                .Where(l => ids.Contains(l.PaymentInstallmentId))
                .Select(l => new { l.PaymentInstallmentId, l.ReminderType })
                .ToListAsync(ct))
            .Select(l => (l.PaymentInstallmentId, l.ReminderType))
            .ToHashSet();

        var messages = new List<EmailMessage>(actionable.Count);

        foreach (var installment in actionable)
        {
            var type = ResolveReminderType(installment.DueDate, today);
            if (type is null || alreadySent.Contains((installment.Id, type.Value)))
                continue;

            var student = installment.PaymentSchedule.Student;
            var name = $"{student.Name} {student.Surname}";

            var message = type.Value switch
            {
                PaymentReminderType.ThreeDaysBefore => email.BuildPaymentReminder(student.Email, name, installment.DueDate, installment.Amount, 3),
                PaymentReminderType.DueToday => email.BuildPaymentReminder(student.Email, name, installment.DueDate, installment.Amount, 0),
                PaymentReminderType.OverdueDay1 => email.BuildPaymentOverdue(student.Email, name, installment.DueDate, installment.Amount, 1),
                PaymentReminderType.OverdueDay3 => email.BuildPaymentOverdue(student.Email, name, installment.DueDate, installment.Amount, 3),
                PaymentReminderType.OverdueDay7 => email.BuildPaymentOverdue(student.Email, name, installment.DueDate, installment.Amount, 7),
                _ => null
            };

            if (message is null)
                continue;

            messages.Add(message);
            context.PaymentReminderLogs.Add(new PaymentReminderLog
            {
                Id = Guid.NewGuid(),
                PaymentInstallmentId = installment.Id,
                ReminderType = type.Value,
                SentAt = DateTime.UtcNow,
                Created = DateTime.UtcNow
            });
        }

        // Stage 1: persist the reminder logs first, so a subsequent email-send failure can
        // never cause them to be lost (which would re-send everything on the next run).
        await context.SaveChangesAsync(ct);

        // Stage 2: send the emails, isolated. A transient SMTP failure is logged but must not
        // throw — the logs are already persisted and the freeze policy still runs afterwards.
        if (messages.Count > 0)
        {
            try
            {
                await email.SendBatchAsync(messages, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send payment reminder emails; reminder logs were already persisted.");
            }
        }
    }

    private static PaymentReminderType? ResolveReminderType(DateOnly dueDate, DateOnly today)
    {
        if (dueDate == today.AddDays(3)) return PaymentReminderType.ThreeDaysBefore;
        if (dueDate == today) return PaymentReminderType.DueToday;
        if (dueDate == today.AddDays(-1)) return PaymentReminderType.OverdueDay1;
        if (dueDate == today.AddDays(-3)) return PaymentReminderType.OverdueDay3;
        if (dueDate == today.AddDays(-7)) return PaymentReminderType.OverdueDay7;
        return null;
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
