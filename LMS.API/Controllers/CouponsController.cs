using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Coupons")]
[Authorize]
public class CouponsController(ICouponService couponService) : BaseApiController
{
    private readonly ICouponService _couponService = couponService;

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<CouponModel[]> GetAllAsync()
        => await _couponService.GetAllAsync();

    [HttpGet("Validate/{code}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<CouponModel> ValidateAsync(string code)
        => await _couponService.ValidateAsync(code);

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<CouponModel> CreateAsync([FromBody] CreateCouponRequest request)
        => await _couponService.CreateAsync(request);

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<CouponModel> UpdateAsync(Guid id, [FromBody] UpdateCouponRequest request)
        => await _couponService.UpdateAsync(id, request);

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task DeleteAsync(Guid id)
        => await _couponService.DeleteAsync(id);
}
