using LMS.Application.Interfaces;
using LMS.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Students")]
[Authorize]
public class StudentTracksController(ITrackEnrollmentService trackEnrollmentService) : BaseApiController
{
    private readonly ITrackEnrollmentService _trackEnrollmentService = trackEnrollmentService;

    [HttpGet("{studentId:guid}/Tracks")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<StudentTrackEnrollmentModel[]> GetStudentTracksAsync(Guid studentId)
    {
        return await _trackEnrollmentService.GetStudentTracksAsync(studentId);
    }

    [HttpPost("{studentId:guid}/Tracks/{trackId:guid}:Enroll")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task EnrollAsync(Guid studentId, Guid trackId)
    {
        await _trackEnrollmentService.EnrollAsync(studentId, trackId);
    }

    [HttpDelete("{studentId:guid}/Tracks/{trackId:guid}:Unenroll")]
    [Authorize(Roles = "Admin")]
    public async Task UnenrollAsync(Guid studentId, Guid trackId)
    {
        await _trackEnrollmentService.UnenrollAsync(studentId, trackId);
    }
}
