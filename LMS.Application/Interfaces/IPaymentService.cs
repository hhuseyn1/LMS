using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IPaymentService
{
    Task<PaymentScheduleModel[]> GetSchedulesAsync(Guid studentId, Guid currentUserId, Roles currentUserRole);
    Task<PaymentScheduleModel> CreateScheduleAsync(Guid studentId, CreatePaymentScheduleRequest request, Guid createdByUserId);
    Task<PaymentScheduleModel> CreateScheduleFromPlanAsync(Guid studentId, CreateScheduleFromPlanRequest request, Guid createdByUserId);
    Task<PaymentScheduleModel> SwitchPaymentPlanAsync(Guid studentId, Guid scheduleId, SwitchPaymentPlanRequest request, Guid callerId);
    Task DeleteScheduleAsync(Guid scheduleId);
    Task<string> CreateCheckoutSessionAsync(Guid installmentId, Guid studentId);
    Task<string> CreateCheckoutSessionAsync(IReadOnlyList<Guid> installmentIds, Guid studentId);
    Task HandleStripeWebhookAsync(string payload, string stripeSignature);
    Task FreezeStudentAsync(Guid studentId);
    Task UnfreezeStudentAsync(Guid studentId);

    Task<Page<OverdueStudentModel>> GetOverdueStudentsAsync(int skip = 0, int take = 15, string? orderBy = null, bool isDescending = true, string? filterBy = null, string? filterValue = null);

    // Batch policy used by the daily reminder job: auto-freeze students >= FreezeOverdueDays
    // overdue (sending one notification each) and auto-unfreeze any frozen student who no
    // longer has an overdue installment. Returns nothing; persists changes.
    Task ApplyOverdueFreezePolicyAsync(CancellationToken ct = default);
}
