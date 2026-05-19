using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Payments")]
[Authorize]
public class PaymentsController(
    ApplicationDbContext context,
    IOptions<StripeSettings> stripeOptions) : BaseApiController
{
    private readonly ApplicationDbContext _context = context;
    private readonly StripeSettings _stripe = stripeOptions.Value;

    [HttpGet("Students/{studentId:guid}/Schedules")]
    [Authorize(Roles = "Admin,Manager,Student")]
    public async Task<PaymentScheduleModel[]> GetSchedulesAsync(Guid studentId)
    {
        var userId = GetUserId();
        var role = GetUserRole();

        if (role == Roles.Student && userId != studentId)
            throw new ForbiddenException();

        var schedules = await _context.PaymentSchedules
            .Where(ps => ps.StudentId == studentId)
            .Include(ps => ps.Installments)
            .OrderByDescending(ps => ps.Created)
            .ToListAsync();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return schedules.Select(ps => new PaymentScheduleModel
        {
            Id = ps.Id,
            Description = ps.Description,
            CreatedAt = ps.Created,
            Installments = ps.Installments
                .OrderBy(i => i.DueDate)
                .Select(i => new PaymentInstallmentModel
                {
                    Id = i.Id,
                    DueDate = i.DueDate,
                    Amount = i.Amount,
                    Label = i.Label,
                    IsPaid = i.PaidAt.HasValue,
                    PaidAt = i.PaidAt,
                    DaysOverdue = i.PaidAt.HasValue ? 0 : Math.Max(0, today.DayNumber - i.DueDate.DayNumber)
                })
                .ToArray()
        }).ToArray();
    }

    [HttpPost("Students/{studentId:guid}/Schedules")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<PaymentScheduleModel> CreateScheduleAsync(Guid studentId, [FromBody] CreatePaymentScheduleRequest request)
    {
        var student = await _context.Students.FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new NotFoundException($"Tələbə tapılmadı: {studentId}");

        var schedule = new PaymentSchedule
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            Description = request.Description,
            CreatedById = GetUserId(),
            Created = DateTime.UtcNow,
            Installments = request.Installments.Select(r => new PaymentInstallment
            {
                Id = Guid.NewGuid(),
                DueDate = r.DueDate,
                Amount = r.Amount,
                Label = r.Label,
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

    [HttpDelete("Schedules/{scheduleId:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task DeleteScheduleAsync(Guid scheduleId)
    {
        var schedule = await _context.PaymentSchedules.FirstOrDefaultAsync(ps => ps.Id == scheduleId)
            ?? throw new NotFoundException($"Cədvəl tapılmadı: {scheduleId}");

        _context.PaymentSchedules.Remove(schedule);
        await _context.SaveChangesAsync();
    }

    [HttpPost("Installments/{installmentId:guid}/Checkout")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> CreateCheckoutSessionAsync(Guid installmentId)
    {
        var studentId = GetUserId();

        var installment = await _context.PaymentInstallments
            .Include(i => i.PaymentSchedule)
            .FirstOrDefaultAsync(i => i.Id == installmentId)
            ?? throw new NotFoundException($"Taksit tapılmadı: {installmentId}");

        if (installment.PaymentSchedule.StudentId != studentId)
            throw new ForbiddenException();

        if (installment.PaidAt.HasValue)
            return BadRequest(new { error = "Bu taksit artıq ödənilib." });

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
                            Name = installment.Label ?? $"Taksit - {installment.DueDate:dd.MM.yyyy}"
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

        var service = new SessionService();
        var session = await service.CreateAsync(options);

        installment.StripeSessionId = session.Id;
        await _context.SaveChangesAsync();

        return Ok(new { url = session.Url });
    }

    [HttpPost("Stripe/Webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> StripeWebhookAsync()
    {
        var payload = await new StreamReader(Request.Body).ReadToEndAsync();
        var sig = Request.Headers["Stripe-Signature"].ToString();

        StripeConfiguration.ApiKey = _stripe.SecretKey;

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(payload, sig, _stripe.WebhookSecret);
        }
        catch
        {
            return BadRequest();
        }

        if (stripeEvent.Type == EventTypes.CheckoutSessionCompleted)
        {
            var session = stripeEvent.Data.Object as Session;
            if (session?.Metadata?.TryGetValue("installment_id", out var idStr) == true
                && Guid.TryParse(idStr, out var installmentId))
            {
                var installment = await _context.PaymentInstallments
                    .FirstOrDefaultAsync(i => i.Id == installmentId);

                if (installment is not null && !installment.PaidAt.HasValue)
                {
                    installment.PaidAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }
            }
        }

        return Ok();
    }

    [HttpPost("Students/{studentId:guid}/Freeze")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task FreezeStudentAsync(Guid studentId)
    {
        var student = await _context.Students
            .Include(s => s.PaymentSchedules)
            .ThenInclude(ps => ps.Installments)
            .FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new NotFoundException($"Tələbə tapılmadı: {studentId}");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var hasLongOverdue = student.PaymentSchedules
            .SelectMany(ps => ps.Installments)
            .Any(i => !i.PaidAt.HasValue && today.DayNumber - i.DueDate.DayNumber > 30);

        if (!hasLongOverdue)
            throw new ParameterValidationException("30 gündən çox keçmiş ödənilməmiş taksit yoxdur.");

        student.IsFrozen = true;
        await _context.SaveChangesAsync();
    }

    [HttpPost("Students/{studentId:guid}/Unfreeze")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task UnfreezeStudentAsync(Guid studentId)
    {
        var student = await _context.Students.FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new NotFoundException($"Tələbə tapılmadı: {studentId}");

        student.IsFrozen = false;
        await _context.SaveChangesAsync();
    }
}
