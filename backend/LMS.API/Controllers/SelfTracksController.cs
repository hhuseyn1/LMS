using LMS.Application.Interfaces;
using LMS.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Students")]
[Authorize]
public class SelfTracksController(ITrackEnrollmentService trackEnrollmentService) : BaseApiController
{
    private readonly ITrackEnrollmentService _trackEnrollmentService = trackEnrollmentService;

    [HttpGet("Me/Tracks")]
    [Authorize(Roles = "Student")]
    public async Task<StudentTrackEnrollmentModel[]> GetMyTracksAsync()
    {
        return await _trackEnrollmentService.GetStudentTracksAsync(GetUserId());
    }
}
