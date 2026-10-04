using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.API.Configs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Dashboard")]
[Authorize(Roles = "Admin,Manager")]
public class DashboardController(IAdminService service) : BaseApiController
{
    private readonly IAdminService _service = service;

    [EnableRateLimiting(RateLimitPolicies.Expensive)]
    [HttpGet]
    public async Task<AdminDashboardStatsModel> GetDashboardStats(int months = 6)
    {
        return await _service.GetDashboardStatsAsync(months);
    }
}