using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Managers")]
[Authorize(Roles = "Admin")]
public class ManagersController(IManagerService managerService) : BaseApiController
{
    private readonly IManagerService _managerService = managerService;

    [HttpGet]
    public async Task<Page<ManagerModel>> GetAllManagersAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false)
    {
        return await _managerService.GetManagersAsync(skip, take, filterBy, filterValue, orderBy, isDescending);
    }

    [HttpGet("{managerId}")]
    public async Task<ManagerModel> GetManagerByIdAsync(Guid managerId)
    {
        return await _managerService.GetManagerByIdAsync(managerId);
    }

    [HttpPost]
    public async Task CreateManagerAsync(CreateManagerRequest request)
    {
        await _managerService.CreateManagerAsync(request);
    }

    [HttpPut("{managerId}")]
    public async Task UpdateManagerAsync(Guid managerId, UpdateManagerRequest request)
    {
        await _managerService.UpdateManagerAsync(managerId, request);
    }

    [HttpDelete("{managerId}")]
    public async Task DeleteManagerAsync(Guid managerId)
    {
        await _managerService.DeleteManagerAsync(managerId);
    }
}