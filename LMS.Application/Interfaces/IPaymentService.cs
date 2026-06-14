using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IPaymentService
{
    Task<PaymentScheduleModel[]> GetSchedulesAsync(Guid studentId, Guid currentUserId, Roles currentUserRole);
    Task<PaymentScheduleModel> CreateScheduleAsync(Guid studentId, CreatePaymentScheduleRequest request, Guid createdByUserId);
    Task<PaymentScheduleModel> CreateScheduleFromPlanAsync(Guid studentId, CreateScheduleFromPlanRequest request, Guid createdByUserId);
    Task DeleteScheduleAsync(Guid scheduleId);
    Task<string> CreateCheckoutSessionAsync(Guid installmentId, Guid studentId);
    Task<string> CreateCheckoutSessionAsync(IReadOnlyList<Guid> installmentIds, Guid studentId);
    Task HandleStripeWebhookAsync(string payload, string stripeSignature);
    Task FreezeStudentAsync(Guid studentId);
    Task UnfreezeStudentAsync(Guid studentId);
}
