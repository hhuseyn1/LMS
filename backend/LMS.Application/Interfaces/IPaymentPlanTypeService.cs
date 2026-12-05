using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IPaymentPlanTypeService
{
    Task<PaymentPlanTypeModel[]> GetAllAsync();
    Task<PaymentPlanTypeModel> CreateAsync(CreatePaymentPlanTypeRequest request);
    Task<PaymentPlanTypeModel> UpdateAsync(Guid id, UpdatePaymentPlanTypeRequest request);
    Task DeleteAsync(Guid id);
}
