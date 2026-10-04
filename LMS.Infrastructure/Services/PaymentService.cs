using LMS.Application.Constants;
using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Application.Models;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Extensions;
using LMS.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using StripeCheckoutSession = Stripe.Checkout.Session;

namespace LMS.Infrastructure.Services;

public class PaymentService(
    ApplicationDbContext context,
    IOptions<StripeSettings> stripeOptions,
    IEmailService emailService,
    IUserService userService,
    ILogger<PaymentService> logger) : IPaymentService
{
    private readonly ApplicationDbContext _context = context;
    private readonly StripeSettings _stripe = stripeOptions.Value;
    private readonly IEmailService _email = emailService;
    private readonly IUserService _users = userService;
    private readonly ILogger<PaymentService> _logger = logger;

    public async Task<PaymentScheduleModel[]> GetSchedulesAsync(Guid studentId, Guid currentUserId, Roles currentUserRole)
    {
        if (currentUserRole == Roles.Student && currentUserId != studentId)
            throw new ForbiddenException();

        var schedules = await _context.PaymentSchedules
            .Where(schedule => schedule.StudentId == studentId)
            .Include(schedule => schedule.Installments)
            .OrderByDescending(schedule => schedule.Created)
            .ToListAsync();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return schedules.Select(schedule => new PaymentScheduleModel
        {
            Id = schedule.Id,
            Description = schedule.Description,
            CreatedAt = BakuTimeConverter.ToBaku(schedule.Created),
            Installments = schedule.Installments
                .OrderBy(installment => installment.DueDate)
                .Select(installment => new PaymentInstallmentModel
                {
                    Id = installment.Id,
                    DueDate = installment.DueDate,
                    Amount = installment.Amount,
                    Label = installment.Label,
                    IsPaid = installment.PaidAt.HasValue,
                    PaidAt = BakuTimeConverter.ToBaku(installment.PaidAt),
                    DaysOverdue = installment.PaidAt.HasValue ? 0 : Math.Max(0, today.DayNumber - installment.DueDate.DayNumber)
                })
                .ToArray()
        }).ToArray();
    }

    public async Task<PaymentScheduleModel> CreateScheduleAsync(Guid studentId, CreatePaymentScheduleRequest request, Guid createdByUserId)
    {
        _ = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireStudentScheduleLockAsync(studentId);

        await GuardActiveScheduleAsync(studentId);

        var schedule = new PaymentSchedule
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            Description = request.Description,
            CreatedById = createdByUserId,
            Created = DateTime.UtcNow,
            Installments = request.Installments.Select(requestInstallment => new PaymentInstallment
            {
                Id = Guid.NewGuid(),
                DueDate = requestInstallment.DueDate,
                Amount = requestInstallment.Amount,
                Label = requestInstallment.Label,
                Created = DateTime.UtcNow
            }).ToList()
        };

        _context.PaymentSchedules.Add(schedule);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new PaymentScheduleModel
        {
            Id = schedule.Id,
            Description = schedule.Description,
            CreatedAt = BakuTimeConverter.ToBaku(schedule.Created),
            Installments = schedule.Installments.Select(installment => new PaymentInstallmentModel
            {
                Id = installment.Id,
                DueDate = installment.DueDate,
                Amount = installment.Amount,
                Label = installment.Label,
                IsPaid = false
            }).ToArray()
        };
    }

    public async Task<PaymentScheduleModel> CreateScheduleFromPlanAsync(Guid studentId, CreateScheduleFromPlanRequest request, Guid createdByUserId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireStudentScheduleLockAsync(studentId);

        var model = await CreateScheduleFromPlanCoreAsync(studentId, request, createdByUserId);

        await transaction.CommitAsync();
        return model;
    }

    private async Task<PaymentScheduleModel> CreateScheduleFromPlanCoreAsync(Guid studentId, CreateScheduleFromPlanRequest request, Guid createdByUserId)
    {
        var student = await _context.Students
            .Include(s => s.Group).ThenInclude(g => g!.Faculty)
            .FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        await GuardActiveScheduleAsync(studentId);

        var plan = await _context.PaymentPlanTypes.FirstOrDefaultAsync(p => p.Id == request.PaymentPlanTypeId && p.IsActive)
            ?? throw new PaymentPlanTypeNotFoundException(request.PaymentPlanTypeId);

        var basePrice = request.BaseCoursePrice
            ?? student.Group?.Faculty?.BasePrice
            ?? throw new ParameterValidationException("BaseCoursePrice",
                "No base price found. Set a faculty base price or provide it manually.");

        var discountPct = request.DiscountPercentage ?? 0;

        var planDiscountMultiplier = 1m - plan.DiscountPercentage / 100m;
        var discountMultiplier = 1m - discountPct / 100m;
        var discountedTotal = basePrice * planDiscountMultiplier * discountMultiplier;

        var effectiveDuration = request.OverrideDurationMonths ?? plan.TotalDurationMonths;

        if (effectiveDuration <= 0)
            throw new ParameterValidationException("OverrideDurationMonths", "Duration must be greater than 0.");

        var installments = GenerateInstallments(plan, request.StartDate, effectiveDuration, discountedTotal);

        var schedule = new PaymentSchedule
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            Description = request.Description ?? plan.Name,
            CreatedById = createdByUserId,
            Created = DateTime.UtcNow,
            PaymentPlanTypeId = plan.Id,
            BaseCoursePrice = basePrice,
            DiscountPct = discountPct > 0 ? discountPct : null,
            Installments = installments
        };

        _context.PaymentSchedules.Add(schedule);
        await _context.SaveChangesAsync();

        return new PaymentScheduleModel
        {
            Id = schedule.Id,
            Description = schedule.Description,
            CreatedAt = BakuTimeConverter.ToBaku(schedule.Created),
            Installments = schedule.Installments.Select(i => new PaymentInstallmentModel
            {
                Id = i.Id,
                DueDate = i.DueDate,
                Amount = i.Amount,
                Label = i.Label,
                IsPaid = false
            }).ToArray()
        };
    }

    public async Task<PaymentScheduleModel> SwitchPaymentPlanAsync(Guid studentId, Guid scheduleId, SwitchPaymentPlanRequest request, Guid callerId)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ParameterValidationException("Reason", "A reason is required to switch plans.");

        var schedule = await _context.PaymentSchedules
            .Include(s => s.Installments)
            .FirstOrDefaultAsync(s => s.Id == scheduleId && s.StudentId == studentId)
            ?? throw new PaymentScheduleNotFoundException(scheduleId);

        var hasPaid = schedule.Installments.Any(i => i.PaidAt.HasValue);
        if (!hasPaid)
            throw new ParameterValidationException("scheduleId",
                "This schedule has no paid installments yet. Delete it and create a new one instead of switching.");

        var unpaid = schedule.Installments
            .Where(i => i.PaidAt == null && i.CancelledAt == null)
            .ToList();

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.AcquireStudentScheduleLockAsync(studentId);

        var now = DateTime.UtcNow;
        var cancelReason = $"Plan switch: {request.Reason!.Trim()}";
        foreach (var installment in unpaid)
        {
            installment.CancelledAt = now;
            installment.CancelledById = callerId;
            installment.CancelReason = cancelReason;
        }

        await ExpireOpenStripeSessionsAsync(unpaid);

        await _context.SaveChangesAsync();

        var newSchedule = await CreateScheduleFromPlanCoreAsync(studentId, new CreateScheduleFromPlanRequest
        {
            PaymentPlanTypeId = request.NewPaymentPlanTypeId,
            StartDate = request.NewStartDate,
            DiscountPercentage = request.DiscountPercentage
        }, callerId);

        await transaction.CommitAsync();
        return newSchedule;
    }

    private async Task ExpireOpenStripeSessionsAsync(IEnumerable<PaymentInstallment> installments)
    {
        StripeConfiguration.ApiKey = _stripe.SecretKey;
        var sessionService = new SessionService();

        foreach (var sessionId in installments
            .Where(i => i.StripeSessionId is not null && !i.PaidAt.HasValue)
            .Select(i => i.StripeSessionId!)
            .Distinct())
        {
            await ExpireSessionAsync(sessionService, sessionId);
        }
    }

    /// <remarks>
    /// A session the customer already completed must never be expired: the money has been taken and the
    /// webhook will mark the installments paid. In that case the caller has to wait for the webhook.
    /// </remarks>
    private static async Task ExpireSessionAsync(SessionService sessionService, string sessionId)
    {
        StripeCheckoutSession existing;
        try
        {
            existing = await sessionService.GetAsync(sessionId);
        }
        catch (StripeException ex) when (ex.StripeError?.Code == "resource_missing")
        {
            return;
        }
        catch (StripeException)
        {
            throw new ParameterValidationException("installmentIds", "The payment provider is temporarily unavailable. Please try again shortly.");
        }

        if (existing.Status == "complete")
            throw new ParameterValidationException("installmentIds",
                "A payment for these installments is already being processed. Please wait a moment and refresh.");

        if (existing.Status != "open")
            return;

        try
        {
            await sessionService.ExpireAsync(sessionId);
        }
        catch (StripeException)
        {
            throw new ParameterValidationException("installmentIds", "The payment provider is temporarily unavailable. Please try again shortly.");
        }
    }

    private async Task GuardActiveScheduleAsync(Guid studentId)
    {

        var hasActive = await _context.PaymentSchedules
            .AnyAsync(s => s.StudentId == studentId
                        && s.Installments.Any(i => !i.PaidAt.HasValue && i.CancelledAt == null));
        if (hasActive)
            throw new StudentAlreadyHasActiveScheduleException(studentId);
    }

    private static List<PaymentInstallment> GenerateInstallments(
        PaymentPlanType plan, DateOnly startDate, int effectiveDuration, decimal discountedTotal)
    {
        var count = (int)Math.Ceiling((double)effectiveDuration / plan.IntervalMonths);
        var amounts = InstallmentMath.Split(discountedTotal, count);
        var installments = new List<PaymentInstallment>();

        for (int i = 0; i < count; i++)
        {
            installments.Add(new PaymentInstallment
            {
                Id = Guid.NewGuid(),
                DueDate = startDate.AddMonths(i * plan.IntervalMonths),
                Amount = amounts[i],
                Label = GetInstallmentLabel(i + 1, count, plan.IntervalMonths),
                Created = DateTime.UtcNow
            });
        }

        return installments;
    }

    private static string GetInstallmentLabel(int num, int total, int intervalMonths)
    {
        if (total == 1) return "Full payment";
        var unit = intervalMonths switch
        {
            1 => "Month",
            3 => "Quarter",
            6 => "Half-year",
            12 => "Year",
            _ => $"{intervalMonths}-month period"
        };
        return $"{unit} {num} of {total}";
    }

    public async Task DeleteScheduleAsync(Guid scheduleId, Guid callerId)
    {
        var schedule = await _context.PaymentSchedules
            .Include(schedule => schedule.Installments)
            .FirstOrDefaultAsync(schedule => schedule.Id == scheduleId)
            ?? throw new PaymentScheduleNotFoundException(scheduleId);

        var unpaid = schedule.Installments
            .Where(installment => !installment.PaidAt.HasValue && installment.CancelledAt == null)
            .ToList();

        await ExpireOpenStripeSessionsAsync(unpaid);

        if (schedule.Installments.Any(installment => installment.PaidAt.HasValue))
        {
            // Payment history is a financial record: close the schedule instead of deleting it.
            var now = DateTime.UtcNow;
            foreach (var installment in unpaid)
            {
                installment.CancelledAt = now;
                installment.CancelledById = callerId;
                installment.CancelReason = "Schedule closed";
                installment.StripeSessionId = null;
            }
        }
        else
        {
            _context.PaymentSchedules.Remove(schedule);
        }

        await _context.SaveChangesAsync();
    }

    public Task<string> CreateCheckoutSessionAsync(Guid installmentId, Guid studentId)
        => CreateCheckoutSessionAsync(new[] { installmentId }, studentId);

    public async Task<string> CreateCheckoutSessionAsync(IReadOnlyList<Guid> installmentIds, Guid studentId)
    {
        var ids = installmentIds?.Distinct().ToArray() ?? [];
        if (ids.Length == 0)
            throw new ParameterValidationException("installmentIds", "Select at least one installment to pay.");

        var installments = await _context.PaymentInstallments
            .Include(installment => installment.PaymentSchedule)
            .Where(installment => ids.Contains(installment.Id))
            .ToListAsync();

        if (installments.Count != ids.Length)
            throw new PaymentInstallmentNotFoundException(ids.First(id => installments.All(i => i.Id != id)));

        foreach (var installment in installments)
        {
            if (installment.PaymentSchedule.StudentId != studentId)
                throw new ForbiddenException();

            if (installment.PaidAt.HasValue)
                throw new ParameterValidationException("installmentIds", "One or more selected installments are already paid.");

            if (installment.CancelledAt.HasValue)
                throw new ParameterValidationException("installmentIds", "One or more selected installments were cancelled.");
        }

        var scheduleIds = installments
            .Select(installment => installment.PaymentScheduleId)
            .Distinct()
            .ToArray();

        foreach (var scheduleId in scheduleIds)
        {
            var unpaidOrdered = await _context.PaymentInstallments
                .Where(installment => installment.PaymentScheduleId == scheduleId && installment.PaidAt == null && installment.CancelledAt == null)
                .OrderBy(installment => installment.DueDate)
                .ToListAsync();

            var selectedForSchedule = installments
                .Where(installment => installment.PaymentScheduleId == scheduleId)
                .Select(installment => installment.Id)
                .ToHashSet();

            var prefixCount = 0;
            while (prefixCount < unpaidOrdered.Count && selectedForSchedule.Contains(unpaidOrdered[prefixCount].Id))
                prefixCount++;

            if (prefixCount != selectedForSchedule.Count && prefixCount < unpaidOrdered.Count)
            {
                var earliestUnpaid = unpaidOrdered[prefixCount];
                var earlierLabel = earliestUnpaid.Label is { Length: > 0 }
                    ? $"{earliestUnpaid.Label} (due {earliestUnpaid.DueDate:dd.MM.yyyy})"
                    : $"the installment due {earliestUnpaid.DueDate:dd.MM.yyyy}";

                throw new ParameterValidationException(
                    "installmentIds",
                    $"Please pay {earlierLabel} before this one.");
            }
        }

        StripeConfiguration.ApiKey = _stripe.SecretKey;
        var sessionService = new SessionService();

        var distinctSessionIds = installments
            .Where(installment => installment.StripeSessionId is not null)
            .Select(installment => installment.StripeSessionId!)
            .Distinct()
            .ToArray();

        if (distinctSessionIds.Length == 1)
        {
            var sessionId = distinctSessionIds[0];

            var carrierIds = await _context.PaymentInstallments
                .Where(installment => installment.StripeSessionId == sessionId)
                .Select(installment => installment.Id)
                .ToListAsync();

            var coversExactly = carrierIds.Count == ids.Length && carrierIds.All(ids.Contains);
            if (coversExactly)
            {
                try
                {
                    var existing = await sessionService.GetAsync(sessionId);
                    if (existing.Status == "open")
                        return existing.Url;
                }
                catch (StripeException)
                {

                }
            }
        }

        foreach (var sessionId in distinctSessionIds)
        {
            await ExpireSessionAsync(sessionService, sessionId);

            await _context.PaymentInstallments
                .Where(installment => installment.StripeSessionId == sessionId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(installment => installment.StripeSessionId, (string?)null));
        }

        var options = new SessionCreateOptions
        {
            PaymentMethodTypes = ["card"],
            LineItems = installments
                .Select(installment => new SessionLineItemOptions
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = "azn",
                        UnitAmount = InstallmentMath.ToMinorUnits(installment.Amount),
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = installment.Label ?? $"Installment - {installment.DueDate:dd.MM.yyyy}"
                        }
                    },
                    Quantity = 1
                })
                .ToList(),
            Mode = "payment",
            SuccessUrl = _stripe.SuccessUrl,
            CancelUrl = _stripe.CancelUrl,
            Metadata = new Dictionary<string, string>
            {

                { "installment_ids", string.Join(",", ids) }
            }
        };

        var session = await sessionService.CreateAsync(options);

        foreach (var installment in installments)
            installment.StripeSessionId = session.Id;

        await _context.SaveChangesAsync();

        return session.Url;
    }

    public async Task HandleStripeWebhookAsync(string payload, string stripeSignature)
    {
        StripeConfiguration.ApiKey = _stripe.SecretKey;

        var stripeEvent = EventUtility.ConstructEvent(payload, stripeSignature, _stripe.WebhookSecret, throwOnApiVersionMismatch: false);

        if (stripeEvent.Type is not (EventTypes.CheckoutSessionCompleted or EventTypes.CheckoutSessionAsyncPaymentSucceeded))
            return;

        if (stripeEvent.Data.Object is not StripeCheckoutSession session)
            return;

        if (session.PaymentStatus != "paid")
        {
            _logger.LogInformation("Stripe session {SessionId} completed without payment ({Status}); ignoring.", session.Id, session.PaymentStatus);
            return;
        }

        var metadataIds = (session.Metadata?.GetValueOrDefault("installment_ids") ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => Guid.TryParse(value, out var id) ? id : (Guid?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToArray();

        // Match on the session id, and fall back to the ids recorded in the session metadata in case
        // the id was cleared locally while the customer was still paying.
        var installments = await _context.PaymentInstallments
            .Include(installment => installment.PaymentSchedule)
            .Where(installment => installment.StripeSessionId == session.Id || metadataIds.Contains(installment.Id))
            .ToListAsync();

        if (installments.Count == 0)
        {
            _logger.LogError("Stripe session {SessionId} was paid but matches no installments.", session.Id);
            return;
        }

        var expectedAmount = installments.Sum(installment => InstallmentMath.ToMinorUnits(installment.Amount));
        if (session.AmountTotal != expectedAmount)
        {
            _logger.LogError(
                "Stripe session {SessionId} paid {Paid} but the installments total {Expected}; not marking them paid.",
                session.Id, session.AmountTotal, expectedAmount);
            return;
        }

        var cancelled = installments.Where(installment => installment.CancelledAt.HasValue && !installment.PaidAt.HasValue).ToList();
        if (cancelled.Count > 0)
            _logger.LogError("Stripe session {SessionId} paid for cancelled installments {Ids}; a manual refund may be needed.", session.Id, cancelled.Select(i => i.Id));

        var ids = installments.Select(installment => installment.Id).ToArray();
        var paidAt = DateTime.UtcNow;

        // Conditional update keeps repeated or concurrent deliveries of the same event harmless.
        var updated = await _context.PaymentInstallments
            .Where(installment => ids.Contains(installment.Id) && installment.PaidAt == null && installment.CancelledAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(installment => installment.PaidAt, paidAt));

        if (updated > 0)
        {
            var studentIds = installments
                .Select(installment => installment.PaymentSchedule.StudentId)
                .Distinct()
                .ToList();

            await AutoUnfreezeResolvedStudentsAsync(studentIds);
        }
    }

    public async Task FreezeStudentAsync(Guid studentId)
    {
        var student = await _context.Students
            .Include(student => student.PaymentSchedules)
            .ThenInclude(schedule => schedule.Installments)
            .FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var today = BakuTimeConverter.Today;
        var hasLongOverdue = student.PaymentSchedules
            .SelectMany(schedule => schedule.Installments)
            .Any(installment => !installment.PaidAt.HasValue && installment.CancelledAt == null
                && today.DayNumber - installment.DueDate.DayNumber >= AppConstants.FreezeOverdueDays);

        if (!hasLongOverdue)
            throw new ParameterValidationException("studentId", $"No unpaid installments are overdue by {AppConstants.FreezeOverdueDays} or more days.");

        student.IsFrozen = true;
        await _context.SaveChangesAsync();
        await _users.DeleteUserSessionsAsync(studentId);
    }

    public async Task UnfreezeStudentAsync(Guid studentId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        student.IsFrozen = false;
        await _context.SaveChangesAsync();
    }

    public async Task<Page<OverdueStudentModel>> GetOverdueStudentsAsync(int skip = 0, int take = 15, string? orderBy = null, bool isDescending = true, string? filterBy = null, string? filterValue = null)
    {
        take = Math.Clamp(take, 0, AppConstants.MaxPageSize);

        if (take == 0)
            return new Page<OverdueStudentModel>();

        var today = BakuTimeConverter.Today;

        var grouped = _context.PaymentInstallments
            .Where(i => i.PaidAt == null && i.CancelledAt == null && i.DueDate < today)
            .GroupBy(i => i.PaymentSchedule.StudentId)
            .Select(g => new
            {
                StudentId = g.Key,
                MinDueDate = g.Min(x => x.DueDate),
                OverdueAmount = g.Sum(x => x.Amount),
                OverdueInstallments = g.Count()
            });

        var joined = from o in grouped
                     join s in _context.Students on o.StudentId equals s.Id
                     select new
                     {
                         o.StudentId,
                         o.MinDueDate,
                         o.OverdueAmount,
                         o.OverdueInstallments,
                         s.Name,
                         s.Surname,
                         s.Email,
                         s.IsFrozen,
                         GroupName = s.Group != null ? s.Group.Name : null
                     };

        if (!string.IsNullOrWhiteSpace(filterBy) && !string.IsNullOrWhiteSpace(filterValue))
        {
            var pattern = $"%{QueryableExtensions.EscapeLikePattern(filterValue.Trim())}%";
            joined = filterBy.ToLowerInvariant() switch
            {
                "fullname" => joined.Where(x => EF.Functions.ILike(x.Name + " " + x.Surname, pattern)),
                "groupname" => joined.Where(x => x.GroupName != null && EF.Functions.ILike(x.GroupName, pattern)),
                _ => joined
            };
        }

        var count = await joined.CountAsync();

        joined = orderBy?.ToLowerInvariant() switch
        {
            "fullname" => isDescending
                ? joined.OrderByDescending(x => x.Name).ThenByDescending(x => x.Surname)
                : joined.OrderBy(x => x.Name).ThenBy(x => x.Surname),
            "groupname" => isDescending
                ? joined.OrderByDescending(x => x.GroupName)
                : joined.OrderBy(x => x.GroupName),
            _ => isDescending
                ? joined.OrderBy(x => x.MinDueDate)
                : joined.OrderByDescending(x => x.MinDueDate)
        };

        var rows = await joined.Skip(skip).Take(take).ToListAsync();

        var items = rows.Select(x => new OverdueStudentModel
        {
            StudentId = x.StudentId,
            FullName = $"{x.Name} {x.Surname}",
            GroupName = x.GroupName,
            Email = x.Email,
            DaysOverdue = today.DayNumber - x.MinDueDate.DayNumber,
            OverdueInstallments = x.OverdueInstallments,
            OverdueAmount = x.OverdueAmount,
            IsFrozen = x.IsFrozen
        }).ToArray();

        return new Page<OverdueStudentModel>
        {
            Count = count,
            Items = items
        };
    }

    public async Task ApplyOverdueFreezePolicyAsync(CancellationToken ct = default)
    {
        var today = BakuTimeConverter.Today;

        var freezeCutoff = today.AddDays(-AppConstants.FreezeOverdueDays);

        var toFreeze = await _context.Students
            .Where(s => !s.IsFrozen && s.PaymentSchedules.Any(ps => ps.Installments.Any(i =>
                i.PaidAt == null && i.CancelledAt == null && i.DueDate <= freezeCutoff)))
            .ToListAsync(ct);

        var emails = new List<EmailMessage>(toFreeze.Count);
        foreach (var student in toFreeze)
        {
            student.IsFrozen = true;
            emails.Add(_email.BuildAccountFrozen(student.Email, $"{student.Name} {student.Surname}"));
        }

        var toUnfreeze = await _context.Students
            .Where(s => s.IsFrozen && !s.PaymentSchedules.Any(ps => ps.Installments.Any(i =>
                i.PaidAt == null && i.CancelledAt == null && i.DueDate < today)))
            .ToListAsync(ct);

        foreach (var student in toUnfreeze)
            student.IsFrozen = false;

        if (toFreeze.Count > 0 || toUnfreeze.Count > 0)
            await _context.SaveChangesAsync(ct);

        foreach (var student in toFreeze)
            await _users.DeleteUserSessionsAsync(student.Id);

        if (emails.Count > 0)
        {
            try
            {
                await _email.SendBatchAsync(emails, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send account-frozen notification emails; freeze policy already applied.");
            }
        }
    }

    private async Task AutoUnfreezeResolvedStudentsAsync(IReadOnlyCollection<Guid> studentIds)
    {
        if (studentIds.Count == 0)
            return;

        var today = BakuTimeConverter.Today;

        var resolved = await _context.Students
            .Where(s => studentIds.Contains(s.Id) && s.IsFrozen && !s.PaymentSchedules.Any(ps => ps.Installments.Any(i =>
                i.PaidAt == null && i.CancelledAt == null && i.DueDate < today)))
            .ToListAsync();

        if (resolved.Count == 0)
            return;

        foreach (var student in resolved)
            student.IsFrozen = false;

        await _context.SaveChangesAsync();
    }
}
