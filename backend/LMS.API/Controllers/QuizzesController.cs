using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Quizzes")]
[Authorize]
public class QuizzesController(IQuizService quizService) : BaseApiController
{
    private readonly IQuizService _quizService = quizService;

    [HttpGet]
    [Authorize(Roles = "Teacher")]
    public async Task<QuizModel[]> GetMyQuizzesAsync(Guid? groupId = null)
        => await _quizService.GetQuizzesForTeacherAsync(GetUserId(), groupId);

    [HttpGet("{quizId:guid}")]
    [Authorize(Roles = "Teacher")]
    public async Task<QuizDetailModel> GetQuizAsync(Guid quizId)
        => await _quizService.GetQuizAsync(quizId, GetUserId());

    [HttpPost]
    [Authorize(Roles = "Teacher")]
    public async Task<Guid> CreateQuizAsync([FromBody] SaveQuizRequest request)
        => await _quizService.CreateQuizAsync(request, GetUserId());

    [HttpPut("{quizId:guid}")]
    [Authorize(Roles = "Teacher")]
    public async Task UpdateQuizAsync(Guid quizId, [FromBody] SaveQuizRequest request)
        => await _quizService.UpdateQuizAsync(quizId, request, GetUserId());

    [HttpDelete("{quizId:guid}")]
    [Authorize(Roles = "Teacher")]
    public async Task DeleteQuizAsync(Guid quizId)
        => await _quizService.DeleteQuizAsync(quizId, GetUserId());

    /// <summary>Opens a live session for the quiz (or returns the one already open).</summary>
    [HttpPost("{quizId:guid}/Sessions")]
    [Authorize(Roles = "Teacher")]
    public async Task<Guid> StartSessionAsync(Guid quizId)
        => await _quizService.StartSessionAsync(quizId, GetUserId());

    /// <summary>Live sessions the signed-in student can join right now.</summary>
    [HttpGet("Live")]
    [Authorize(Roles = "Student")]
    public async Task<LiveQuizSessionModel[]> GetLiveSessionsAsync()
        => await _quizService.GetLiveSessionsForStudentAsync(GetUserId());
}
