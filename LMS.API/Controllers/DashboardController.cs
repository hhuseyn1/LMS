using LMS.Application.Interfaces;
using LMS.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Dashboard")]
[Authorize(Roles = "Admin,Manager")]
public class DashboardController(IAdminService service) : BaseApiController
{
    private readonly IAdminService _service = service;

    [HttpGet]
    public async Task<AdminDashboardStatsModel> GetDashboardStats(int months = 6)
    {
        return await _service.GetDashboardStatsAsync(months);
    }
}