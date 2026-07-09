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

    // Self-scoped roadmap for the logged-in student. IDOR-proof: the student id is taken
    // from the JWT (GetUserId()), never from the route, so a student can only ever read
    // their own enrollments. Reuses the Phase 2 service method unchanged.
    [HttpGet("Me/Tracks")]
    [Authorize(Roles = "Student")]
    public async Task<StudentTrackEnrollmentModel[]> GetMyTracksAsync()
    {
        return await _trackEnrollmentService.GetStudentTracksAsync(GetUserId());
    }
}
