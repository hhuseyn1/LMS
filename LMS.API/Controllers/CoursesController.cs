using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Courses")]
[Authorize]
public class CoursesController(ICourseService courseService) : BaseApiController
{
    private readonly ICourseService _courseService = courseService;

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<CourseModel[]> GetCoursesAsync()
    {
        return await _courseService.GetCoursesAsync();
    }

    [HttpGet("{courseId:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<CourseModel> GetCourseByIdAsync(Guid courseId)
    {
        return await _courseService.GetCourseByIdAsync(courseId);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    public async Task CreateCourseAsync(CreateCourseRequest request)
    {
        await _courseService.CreateCourseAsync(request);
    }

    [HttpPut("{courseId:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task UpdateCourseAsync(Guid courseId, UpdateCourseRequest request)
    {
        await _courseService.UpdateCourseAsync(courseId, request);
    }

    [HttpDelete("{courseId:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task DeleteCourseAsync(Guid courseId)
    {
        await _courseService.DeleteCourseAsync(courseId);
    }
}
