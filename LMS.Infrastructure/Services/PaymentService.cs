using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using StripeCheckoutSession = Stripe.Checkout.Session;

namespace LMS.Infrastructure.Services;

public class PaymentService(
    ApplicationDbContext context,
    IOptions<StripeSettings> stripeOptions) : IPaymentService
{
    private readonly ApplicationDbContext _context = context;
    private readonly StripeSettings _stripe = stripeOptions.Value;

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
            CreatedAt = schedule.Created,
            Installments = schedule.Installments
                .OrderBy(installment => installment.DueDate)
                .Select(installment => new PaymentInstallmentModel
                {
                    Id = installment.Id,
                    DueDate = installment.DueDate,
                    Amount = installment.Amount,
                    Label = installment.Label,
                    IsPaid = installment.PaidAt.HasValue,
                    PaidAt = installment.PaidAt,
                    DaysOverdue = installment.PaidAt.HasValue ? 0 : Math.Max(0, today.DayNumber - installment.DueDate.DayNumber)
                })
                .ToArray()
        }).ToArray();
    }

    public async Task<PaymentScheduleModel> CreateScheduleAsync(Guid studentId, CreatePaymentScheduleRequest request, Guid createdByUserId)
    {
        _ = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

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

        return new PaymentScheduleModel
        {
            Id = schedule.Id,
            Description = schedule.Description,
            CreatedAt = schedule.Created,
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

        decimal couponDiscount = 0;
        string? couponCode = null;

        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            var now = DateTime.UtcNow;
            var coupon = await _context.Coupons.FirstOrDefaultAsync(c =>
                c.Code == request.CouponCode.ToUpperInvariant()
                && c.IsActive
                && (c.ValidFrom == null || c.ValidFrom <= now)
                && (c.ValidTo == null || c.ValidTo >= now)
                && (c.MaxUsages == null || c.CurrentUsages < c.MaxUsages))
                ?? throw new CouponNotFoundException(request.CouponCode);

            couponDiscount = coupon.DiscountPercentage;
            couponCode = coupon.Code;

            // Atomic conditional increment — closes the read-then-increment race.
            var updated = await _context.Coupons
                .Where(c => c.Id == coupon.Id
                         && (c.MaxUsages == null || c.CurrentUsages < c.MaxUsages))
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.CurrentUsages, c => c.CurrentUsages + 1));

            if (updated == 0)
                throw new ParameterValidationException("CouponCode", "Coupon has reached its maximum usage limit.");
        }

        var planDiscountMultiplier = 1m - plan.DiscountPercentage / 100m;
        var couponDiscountMultiplier = 1m - couponDiscount / 100m;
        var discountedTotal = basePrice * planDiscountMultiplier * couponDiscountMultiplier;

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
            CouponDiscountPct = couponDiscount > 0 ? couponDiscount : null,
            CouponCode = couponCode,
            Installments = installments
        };

        _context.PaymentSchedules.Add(schedule);
        await _context.SaveChangesAsync();

        return new PaymentScheduleModel
        {
            Id = schedule.Id,
            Description = schedule.Description,
            CreatedAt = schedule.Created,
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

    private async Task GuardActiveScheduleAsync(Guid studentId)
    {
        var hasActive = await _context.PaymentSchedules
            .AnyAsync(s => s.StudentId == studentId
                        && s.Installments.Any(i => !i.PaidAt.HasValue));
        if (hasActive)
            throw new StudentAlreadyHasActiveScheduleException(studentId);
    }

    private static List<PaymentInstallment> GenerateInstallments(
        PaymentPlanType plan, DateOnly startDate, int effectiveDuration, decimal discountedTotal)
    {
        var count = (int)Math.Ceiling((double)effectiveDuration / plan.IntervalMonths);
        var amount = Math.Round(discountedTotal / count, 2);
        var installments = new List<PaymentInstallment>();

        for (int i = 0; i < count; i++)
        {
            installments.Add(new PaymentInstallment
            {
                Id = Guid.NewGuid(),
                DueDate = startDate.AddMonths(i * plan.IntervalMonths),
                Amount = amount,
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

    public async Task DeleteScheduleAsync(Guid scheduleId)
    {
        var schedule = await _context.PaymentSchedules
            .Include(schedule => schedule.Installments)
            .FirstOrDefaultAsync(schedule => schedule.Id == scheduleId)
            ?? throw new PaymentScheduleNotFoundException(scheduleId);

        // Expire any open Stripe sessions so deleted installments can't still be paid.
        StripeConfiguration.ApiKey = _stripe.SecretKey;
        var sessionService = new SessionService();

        foreach (var installment in schedule.Installments
            .Where(i => i.StripeSessionId is not null && !i.PaidAt.HasValue))
        {
            try
            {
                await sessionService.ExpireAsync(installment.StripeSessionId!);
            }
            catch (StripeException)
            {
                // Already expired or not found — ignore.
            }
        }

        _context.PaymentSchedules.Remove(schedule);
        await _context.SaveChangesAsync();
    }

    public async Task<string> CreateCheckoutSessionAsync(Guid installmentId, Guid studentId)
    {
        var installment = await _context.PaymentInstallments
            .Include(installment => installment.PaymentSchedule)
            .FirstOrDefaultAsync(installment => installment.Id == installmentId)
            ?? throw new PaymentInstallmentNotFoundException(installmentId);

        if (installment.PaymentSchedule.StudentId != studentId)
            throw new ForbiddenException();

        if (installment.PaidAt.HasValue)
            throw new ParameterValidationException("installmentId", "This installment has already been paid.");

        StripeConfiguration.ApiKey = _stripe.SecretKey;

        // Reuse an already-open session instead of creating a duplicate (double-payment guard).
        if (installment.StripeSessionId is not null)
        {
            try
            {
                var existing = await new SessionService().GetAsync(installment.StripeSessionId);
                if (existing.Status == "open")
                    return existing.Url;
            }
            catch (StripeException)
            {
                // Session expired or not found — fall through and create a new one.
            }
        }

        var options = new SessionCreateOptions
        {
            PaymentMethodTypes = ["card"],
            LineItems =
            [
                new SessionLineItemOptions
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = "azn",
                        UnitAmount = (long)(installment.Amount * 100),
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = installment.Label ?? $"Installment - {installment.DueDate:dd.MM.yyyy}"
                        }
                    },
                    Quantity = 1
                }
            ],
            Mode = "payment",
            SuccessUrl = _stripe.SuccessUrl,
            CancelUrl = _stripe.CancelUrl,
            Metadata = new Dictionary<string, string>
            {
                { "installment_id", installmentId.ToString() }
            }
        };

        var sessionService = new SessionService();
        var session = await sessionService.CreateAsync(options);

        installment.StripeSessionId = session.Id;
        await _context.SaveChangesAsync();

        return session.Url;
    }

    public async Task HandleStripeWebhookAsync(string payload, string stripeSignature)
    {
        StripeConfiguration.ApiKey = _stripe.SecretKey;

        var stripeEvent = EventUtility.ConstructEvent(payload, stripeSignature, _stripe.WebhookSecret);

        if (stripeEvent.Type == EventTypes.CheckoutSessionCompleted)
        {
            var session = stripeEvent.Data.Object as StripeCheckoutSession;
            if (session?.Metadata?.TryGetValue("installment_id", out var idStr) == true
                && Guid.TryParse(idStr, out var installmentId))
            {
                var installment = await _context.PaymentInstallments
                    .FirstOrDefaultAsync(installment => installment.Id == installmentId);

                if (installment is not null && !installment.PaidAt.HasValue)
                {
                    installment.PaidAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }
            }
        }
    }

    public async Task FreezeStudentAsync(Guid studentId)
    {
        var student = await _context.Students
            .Include(student => student.PaymentSchedules)
            .ThenInclude(schedule => schedule.Installments)
            .FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var hasLongOverdue = student.PaymentSchedules
            .SelectMany(schedule => schedule.Installments)
            .Any(installment => !installment.PaidAt.HasValue && today.DayNumber - installment.DueDate.DayNumber > 30);

        if (!hasLongOverdue)
            throw new ParameterValidationException("studentId", "No unpaid installments are overdue by more than 30 days.");

        student.IsFrozen = true;
        await _context.SaveChangesAsync();
    }

    public async Task UnfreezeStudentAsync(Guid studentId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(student => student.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        student.IsFrozen = false;
        await _context.SaveChangesAsync();
    }
}
