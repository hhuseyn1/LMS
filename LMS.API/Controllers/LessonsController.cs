using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Lessons")]
[Authorize]
public class LessonsController(ILessonService lessonService) : BaseApiController
{
    private readonly ILessonService _lessonService = lessonService;

    [HttpGet("Group/{groupId}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<LessonModel[]> GetForGroup(Guid groupId, [FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        return await _lessonService.GetLessonsForGroupAsync(groupId, from, to);
    }

    [HttpGet("Student/{studentId}")]
    [Authorize(Roles = "Admin,Manager,Student")]
    public async Task<LessonModel[]> GetForStudent(Guid studentId, [FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        return await _lessonService.GetLessonsForStudentAsync(studentId, from, to, GetUserId(), GetUserRole());
    }

    [HttpGet("Teacher/{teacherId}")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task<LessonModel[]> GetForTeacher(Guid teacherId, [FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        return await _lessonService.GetLessonsForTeacherAsync(teacherId, from, to, GetUserId(), GetUserRole());
    }

    [HttpPatch("{lessonId:guid}/Substitute")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task AssignSubstitute(Guid lessonId, [FromBody] AssignSubstituteRequest request)
    {
        await _lessonService.AssignSubstituteAsync(lessonId, request.SubstituteTeacherId);
    }

    [HttpPost("Override")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task OverrideLesson([FromBody] OverrideLessonRequest request)
    {
        await _lessonService.OverrideLessonAsync(request);
    }
}