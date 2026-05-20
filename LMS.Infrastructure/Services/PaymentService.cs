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

    public async Task DeleteScheduleAsync(Guid scheduleId)
    {
        var schedule = await _context.PaymentSchedules.FirstOrDefaultAsync(schedule => schedule.Id == scheduleId)
            ?? throw new PaymentScheduleNotFoundException(scheduleId);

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
