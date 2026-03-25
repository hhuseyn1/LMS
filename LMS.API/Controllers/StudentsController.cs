using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Students")]
[Authorize]
public class StudentsController(IStudentService studentService) : BaseApiController
{
    private readonly IStudentService _studentService = studentService;

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<Page<StudentModel>> GetAllStudentsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false)
    {
        return await _studentService.GetStudentsAsync(skip, take, filterBy, filterValue, orderBy, isDescending);
    }

    [HttpGet("{studentId}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<StudentModel> GetStudentByIdAsync(Guid studentId)
    {
        return await _studentService.GetStudentByIdAsync(studentId);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    public async Task CreateStudentAsync([FromBody] CreateStudentRequest request)
    {
        await _studentService.CreateStudentAsync(request);
    }

    [HttpPut("{studentId}")]
    [Authorize(Roles = "Admin,Manager,Student")]
    public async Task UpdateStudentAsync(Guid studentId, UpdateStudentRequest request)
    {
        await _studentService.UpdateStudentAsync(studentId, request);
    }

    [HttpDelete("{studentId}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task DeleteStudentAsync(Guid studentId)
    {
        await _studentService.DeleteStudentAsync(studentId);
    }

    [HttpPost("{studentId}/Groups/{groupId}:Assign")]
    [Authorize(Roles = "Admin,Manager")]
    public Task AssignStudentToGroup(Guid studentId, Guid groupId)
    {
        return _studentService.AssignStudentToGroupAsync(studentId, groupId);
    }

    [HttpDelete("{studentId}/Groups:Remove")]
    [Authorize(Roles = "Admin,Manager")]
    public Task RemoveStudentFromGroup(Guid studentId)
    {
        return _studentService.RemoveStudentFromGroupAsync(studentId);
    }
}