using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Teachers")]
[Authorize]
public class TeachersController(ITeacherService teacherService) : BaseApiController
{
    private readonly ITeacherService _teacherService = teacherService;

    [HttpGet]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task<Page<TeacherModel>> GetAllTeachersAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false)
    {
        return await _teacherService.GetTeachersAsync(skip, take, filterBy, filterValue, orderBy, isDescending);
    }

    [HttpGet("{teacherId}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<TeacherModel> GetTeacherByIdAsync(Guid teacherId)
    {
        return await _teacherService.GetTeacherByIdAsync(teacherId);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    public async Task CreateTeacherAsync(CreateTeacherRequest request)
    {
        await _teacherService.CreateTeacherAsync(request);
    }

    [HttpPut("{teacherId}")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task UpdateTeacherAsync(Guid teacherId, UpdateTeacherRequest request)
    {
        await _teacherService.UpdateTeacherAsync(teacherId, request);
    }

    [HttpPatch("Profile")]
    [Authorize(Roles = "Teacher")]
    public async Task UpdateTeacherProfileAsync([FromBody] UpdateTeacherProfileRequest request)
    {
        await _teacherService.UpdateProfileAsync(GetUserId(), request);
    }

    [HttpDelete("{teacherId}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task DeleteTeacherAsync(Guid teacherId)
    {
        await _teacherService.DeleteTeacherAsync(teacherId);
    }
}