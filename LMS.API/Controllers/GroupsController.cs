using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Groups")]
[Authorize] 
public class GroupsController(IGroupService groupService) : BaseApiController
{
    private readonly IGroupService _groupService = groupService;

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<Page<GroupModel>> GetGroupsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false, Guid? facultyId = null)
    {
        return await _groupService.GetGroupsAsync(skip, take, filterBy, filterValue, orderBy, isDescending, facultyId);
    }

    [HttpGet("{groupId}")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task<GroupModel> GetGroupByIdAsync(Guid groupId)
    {
        return await _groupService.GetGroupByIdAsync(groupId, GetUserId(), GetUserRole());
    }

    [HttpGet("Student")]
    [Authorize(Roles = "Student")]
    public async Task<GroupModel> GetGroupByStudentIdAsync()
    {
        var studentId = GetUserId();
        return await _groupService.GetGroupByStudentIdAsync(studentId);
    }

    [HttpGet("Teacher")]
    [Authorize(Roles = "Teacher")]
    public async Task<Page<GroupModel>> GetTeacherGroupsAsync(int skip = 0, int take = 15)
    {
        var teacherId = GetUserId();
        return await _groupService.GetTeacherGroupsAsync(teacherId, skip, take);
    }

    [HttpGet("ByTeacher/{teacherId:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<Page<GroupModel>> GetGroupsByTeacherIdAsync(Guid teacherId, int skip = 0, int take = 15)
    {
        return await _groupService.GetTeacherGroupsAsync(teacherId, skip, take);
    }

    [HttpGet("{groupId}/Teacher")]
    [Authorize(Roles = "Teacher")]
    public async Task<GroupModel> GetTeacherGroupByIdAsync(Guid groupId)
    {
        var teacherId = GetUserId();
        return await _groupService.GetTeacherGroupByIdAsync(teacherId, groupId);
    }

    [HttpGet("{groupId}/Students")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task<Page<StudentModel>> GetGroupStudentsAsync(Guid groupId, int skip = 0, int take = 15)
    {
        return await _groupService.GetGroupStudentsAsync(groupId, GetUserId(), GetUserRole(), skip, take);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    public async Task CreateGroupAsync(CreateGroupRequest request)
    {
        await _groupService.CreateGroupAsync(request);
    }

    [HttpPut("{groupId}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task UpdateGroupAsync(Guid groupId, UpdateGroupRequest request)
    {
        await _groupService.UpdateGroupAsync(groupId, request);
    }

    [HttpPatch("{groupId}/Settings")]
    [Authorize(Roles = "Admin,Manager")]
    public Task UpdateGroupSettingsAsync(Guid groupId, [FromBody] UpdateGroupSettingsRequest request)
    {
        return _groupService.UpdateGroupSettingsAsync(groupId, request);
    }

    [HttpDelete("{groupId}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task DeleteGroupAsync(Guid groupId)
    {
        await _groupService.DeleteGroupAsync(groupId);
    }

    [HttpPost("{groupId}/Teachers/{teacherId}")]
    [Authorize(Roles = "Admin,Manager")]
    public Task AddTeacherToGroup(Guid groupId, Guid teacherId)
    {
        return _groupService.AddTeacherToGroupAsync(groupId, teacherId);
    }

    [HttpDelete("{groupId}/Teachers/{teacherId}")]
    [Authorize(Roles = "Admin,Manager")]
    public Task RemoveTeacherFromGroup(Guid groupId, Guid teacherId, [FromQuery] Guid? replacementTeacherId = null)
    {
        return _groupService.RemoveTeacherFromGroupAsync(groupId, teacherId, replacementTeacherId);
    }
}
