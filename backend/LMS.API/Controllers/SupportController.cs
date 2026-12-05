using LMS.Application.Interfaces;
using LMS.Application.Models.Requests;
using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.API.Configs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Support")]
[Authorize(AuthenticationSchemes = "AuthScheme")]
public class SupportController(ISupportService supportService) : BaseApiController
{
    [EnableRateLimiting(RateLimitPolicies.Support)]
    [HttpPost("Tickets")]
    [Authorize(Roles = "Student,Teacher")]
    public async Task<Guid> CreateTicketAsync([FromBody] CreateSupportTicketRequest request)
    {
        var userId = GetUserId();
        var role = GetUserRole();
        return await supportService.CreateTicketAsync(userId, role, request);
    }

    [HttpGet("Tickets")]
    public async Task<Page<SupportTicketModel>> GetTicketsAsync(
        [FromQuery] int skip = 0,
        [FromQuery] int take = 20,
        [FromQuery] SupportTicketStatus? status = null)
    {
        var userId = GetUserId();
        var role = GetUserRole();
        return await supportService.GetTicketsAsync(userId, role, skip, take, status);
    }

    [HttpGet("Tickets/{ticketId:guid}")]
    public async Task<SupportTicketDetailModel> GetTicketDetailAsync(Guid ticketId)
    {
        var userId = GetUserId();
        var role = GetUserRole();
        return await supportService.GetTicketDetailAsync(ticketId, userId, role);
    }

    [HttpPatch("Tickets/{ticketId:guid}/Status")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task UpdateStatusAsync(Guid ticketId, [FromBody] UpdateSupportTicketStatusRequest request)
    {
        await supportService.UpdateStatusAsync(ticketId, request.Status);
    }

    [HttpPost("Tickets/{ticketId:guid}/Close")]
    [Authorize(Roles = "Student,Teacher")]
    public async Task CloseOwnTicketAsync(Guid ticketId)
    {
        var userId = GetUserId();
        await supportService.CloseOwnTicketAsync(ticketId, userId);
    }

    [HttpGet("Analytics")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<SupportAnalyticsModel> GetAnalyticsAsync()
    {
        return await supportService.GetAnalyticsAsync();
    }
}
