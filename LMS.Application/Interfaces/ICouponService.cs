using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface ICouponService
{
    Task<CouponModel[]> GetAllAsync();
    Task<CouponModel> ValidateAsync(string code);
    Task<CouponModel> CreateAsync(CreateCouponRequest request);
    Task<CouponModel> UpdateAsync(Guid id, UpdateCouponRequest request);
    Task DeleteAsync(Guid id);
}
