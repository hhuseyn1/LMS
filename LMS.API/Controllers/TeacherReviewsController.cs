using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/TeacherReviews")]
public class TeacherReviewsController(ITeacherReviewService reviewService) : BaseApiController
{
    private readonly ITeacherReviewService _reviewService = reviewService;

    [HttpGet("Pending")]
    [Authorize(Roles = "Student")]
    public async Task<PendingReviewModel[]> GetPendingAsync()
    {
        return await _reviewService.GetPendingAsync(GetUserId());
    }

    [HttpPost]
    [Authorize(Roles = "Student")]
    public async Task SubmitAsync([FromBody] SubmitTeacherReviewRequest request)
    {
        await _reviewService.SubmitAsync(request, GetUserId());
    }

    [HttpGet]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<TeacherReviewModel[]> GetAllAsync()
    {
        return await _reviewService.GetAllAsync();
    }

    [HttpGet("Ratings")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<TeacherRatingModel[]> GetRatingsAsync()
    {
        return await _reviewService.GetRatingsAsync();
    }
}
