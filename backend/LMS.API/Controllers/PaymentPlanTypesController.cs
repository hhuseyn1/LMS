using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/PaymentPlanTypes")]
[Authorize]
public class PaymentPlanTypesController(IPaymentPlanTypeService planTypeService) : BaseApiController
{
    private readonly IPaymentPlanTypeService _planTypeService = planTypeService;

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<PaymentPlanTypeModel[]> GetAllAsync()
        => await _planTypeService.GetAllAsync();

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<PaymentPlanTypeModel> CreateAsync([FromBody] CreatePaymentPlanTypeRequest request)
        => await _planTypeService.CreateAsync(request);

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<PaymentPlanTypeModel> UpdateAsync(Guid id, [FromBody] UpdatePaymentPlanTypeRequest request)
        => await _planTypeService.UpdateAsync(id, request);

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task DeleteAsync(Guid id)
        => await _planTypeService.DeleteAsync(id);
}
