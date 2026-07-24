using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Students/{studentId}/AcademicLeave")]
[Authorize(Roles = "Admin,Manager")]
public class AcademicLeaveController(IAcademicLeaveService academicLeaveService) : BaseApiController
{
    private readonly IAcademicLeaveService _academicLeaveService = academicLeaveService;

    [HttpGet]
    public async Task<AcademicLeaveModel[]> GetLeavesAsync(Guid studentId)
    {
        return await _academicLeaveService.GetLeavesAsync(studentId);
    }

    [HttpPost]
    public async Task<AcademicLeaveModel> GrantLeaveAsync(Guid studentId, [FromBody] GrantAcademicLeaveRequest request)
    {
        return await _academicLeaveService.GrantLeaveAsync(studentId, request, GetUserId());
    }

    [HttpPost("{leaveId}/End")]
    public async Task EndLeaveAsync(Guid studentId, Guid leaveId)
    {
        await _academicLeaveService.EndLeaveAsync(studentId, leaveId);
    }
}
