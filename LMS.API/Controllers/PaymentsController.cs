using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Stripe;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Payments")]
[Authorize]
public class PaymentsController(IPaymentService paymentService, ILogger<PaymentsController> logger) : BaseApiController
{
    private readonly IPaymentService _paymentService = paymentService;
    private readonly ILogger<PaymentsController> _logger = logger;

    [HttpGet("Students/{studentId:guid}/Schedules")]
    [Authorize(Roles = "Admin,Manager,Student")]
    public async Task<PaymentScheduleModel[]> GetSchedulesAsync(Guid studentId)
        => await _paymentService.GetSchedulesAsync(studentId, GetUserId(), GetUserRole());

    [HttpPost("Students/{studentId:guid}/Schedules")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<PaymentScheduleModel> CreateScheduleAsync(Guid studentId, [FromBody] CreatePaymentScheduleRequest request)
        => await _paymentService.CreateScheduleAsync(studentId, request, GetUserId());

    [HttpPost("Students/{studentId:guid}/Schedules/FromPlan")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<PaymentScheduleModel> CreateScheduleFromPlanAsync(Guid studentId, [FromBody] CreateScheduleFromPlanRequest request)
        => await _paymentService.CreateScheduleFromPlanAsync(studentId, request, GetUserId());

    [HttpPost("Students/{studentId:guid}/Schedules/{scheduleId:guid}:SwitchPlan")]
    [Authorize(Roles = "Admin")]
    public async Task<PaymentScheduleModel> SwitchPaymentPlanAsync(Guid studentId, Guid scheduleId, [FromBody] SwitchPaymentPlanRequest request)
        => await _paymentService.SwitchPaymentPlanAsync(studentId, scheduleId, request, GetUserId());

    [HttpDelete("Schedules/{scheduleId:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task DeleteScheduleAsync(Guid scheduleId)
        => await _paymentService.DeleteScheduleAsync(scheduleId, GetUserId());

    [HttpPost("Installments/{installmentId:guid}/Checkout")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> CreateCheckoutSessionAsync(Guid installmentId)
    {
        var url = await _paymentService.CreateCheckoutSessionAsync(installmentId, GetUserId());
        return Ok(new { url });
    }

    [HttpPost("Checkout")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> CreateCheckoutSessionAsync([FromBody] CheckoutInstallmentsRequest request)
    {
        var url = await _paymentService.CreateCheckoutSessionAsync(request.InstallmentIds, GetUserId());
        return Ok(new { url });
    }

    [HttpPost("Stripe/Webhook")]
    [AllowAnonymous]
    [DisableRateLimiting]
    public async Task<IActionResult> StripeWebhookAsync()
    {
        var payload = await new StreamReader(Request.Body).ReadToEndAsync();
        var sig = Request.Headers["Stripe-Signature"].ToString();

        _logger.LogInformation(
            "Stripe webhook received: payload length {PayloadLength}, signature header {SignatureState}.",
            payload.Length,
            string.IsNullOrEmpty(sig) ? "MISSING" : "present");

        try
        {
            await _paymentService.HandleStripeWebhookAsync(payload, sig);
            return Ok();
        }
        catch (StripeException ex)
        {

            _logger.LogWarning(ex, "Stripe webhook rejected (signature verification or processing failed).");
            return BadRequest();
        }
        catch (Exception ex) when (ex is Newtonsoft.Json.JsonException or NullReferenceException or ArgumentException)
        {
            _logger.LogWarning(ex, "Stripe webhook rejected (malformed payload).");
            return BadRequest();
        }
    }

    [HttpPost("Students/{studentId:guid}/Freeze")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task FreezeStudentAsync(Guid studentId)
        => await _paymentService.FreezeStudentAsync(studentId);

    [HttpPost("Students/{studentId:guid}/Unfreeze")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task UnfreezeStudentAsync(Guid studentId)
        => await _paymentService.UnfreezeStudentAsync(studentId);

    [HttpGet("Overdue")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<Page<OverdueStudentModel>> GetOverdueStudentsAsync(int skip = 0, int take = 15, string? orderBy = null, bool isDescending = true, string? filterBy = null, string? filterValue = null)
        => await _paymentService.GetOverdueStudentsAsync(skip, take, orderBy, isDescending, filterBy, filterValue);
}
