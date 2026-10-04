using LMS.Application.Interfaces;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.API.Configs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Marketplace")]
[Authorize(Roles = "Admin,Manager,Student")]
public class MarketplaceController(IMarketplaceService marketplaceService) : BaseApiController
{
    private const long MaxImageBytes = 5 * 1024 * 1024;

    private readonly IMarketplaceService _marketplaceService = marketplaceService;

    [HttpGet("Items")]
    public async Task<MarketItemModel[]> GetItems()
    {
        return await _marketplaceService.GetItemsAsync(includeInactive: GetUserRole() != Roles.Student);
    }

    [HttpPost("Items")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task CreateItem([FromBody] CreateMarketItemRequest request)
    {
        await _marketplaceService.CreateItemAsync(request);
    }

    [HttpPut("Items/{itemId}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task UpdateItem(Guid itemId, [FromBody] UpdateMarketItemRequest request)
    {
        await _marketplaceService.UpdateItemAsync(itemId, request);
    }

    [HttpDelete("Items/{itemId}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task DeleteItem(Guid itemId)
    {
        await _marketplaceService.DeleteItemAsync(itemId);
    }

    [EnableRateLimiting(RateLimitPolicies.Uploads)]
    [HttpPost("Items/Image:Upload")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<string> UploadImage(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            throw new ParameterValidationException(nameof(file), "Choose an image to upload.");

        if (file.Length > MaxImageBytes)
            throw new ParameterValidationException("file", "The image must be 5 MB or smaller.");

        await using var stream = file.OpenReadStream();
        return await _marketplaceService.UploadImageAsync(stream, file.FileName);
    }

    [HttpGet("Balance")]
    [Authorize(Roles = "Student")]
    public async Task<MarketBalanceModel> GetBalance()
    {
        return await _marketplaceService.GetBalanceAsync(GetUserId());
    }

    [HttpPost("Items/{itemId}:Purchase")]
    [Authorize(Roles = "Student")]
    public async Task<MarketOrderModel> Purchase(Guid itemId)
    {
        return await _marketplaceService.PurchaseAsync(GetUserId(), itemId);
    }

    [HttpGet("Orders/My")]
    [Authorize(Roles = "Student")]
    public async Task<MarketOrderModel[]> GetMyOrders()
    {
        return await _marketplaceService.GetStudentOrdersAsync(GetUserId());
    }

    [HttpGet("Orders")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<Page<MarketOrderModel>> GetOrders(int skip = 0, int take = 15, MarketOrderStatus? status = null)
    {
        return await _marketplaceService.GetOrdersAsync(skip, take, status);
    }

    [HttpPut("Orders/{orderId}/Status")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task UpdateOrderStatus(Guid orderId, [FromBody] UpdateMarketOrderStatusRequest request)
    {
        await _marketplaceService.UpdateOrderStatusAsync(orderId, request);
    }
}
