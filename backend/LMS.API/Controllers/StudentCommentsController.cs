using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Students/{studentId}/Comments")]
[Authorize(Roles = "Admin,Manager,Teacher")]
public class StudentCommentsController(IStudentCommentService commentService) : BaseApiController
{
    private readonly IStudentCommentService _commentService = commentService;

    [HttpGet]
    public async Task<StudentCommentModel[]> GetCommentsAsync(Guid studentId)
    {
        return await _commentService.GetCommentsAsync(studentId, GetUserId(), GetUserRole());
    }

    [HttpPost]
    [Authorize(Roles = "Teacher")]
    public async Task<StudentCommentModel> AddCommentAsync(Guid studentId, [FromBody] CreateStudentCommentRequest request)
    {
        return await _commentService.AddCommentAsync(studentId, request, GetUserId());
    }
}

[Route("Api/V1.0/Me/Comments")]
[Authorize(Roles = "Student")]
public class MyCommentsController(IStudentCommentService commentService) : BaseApiController
{
    private readonly IStudentCommentService _commentService = commentService;

    [HttpGet]
    public async Task<StudentCommentModel[]> GetMyCommentsAsync()
    {
        return await _commentService.GetCommentsAsync(GetUserId());
    }
}
