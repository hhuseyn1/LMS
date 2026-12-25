using FluentValidation;
using LMS.API.Models.Requests;
using LMS.Application.Interfaces;
using LMS.Application.Models.Requests;
using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Helpers;
using LMS.API.Configs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Homeworks")]
[Authorize]
public class HomeworksController(IHomeworkService homeworkService) : BaseApiController
{
    private readonly IHomeworkService _homeworkService = homeworkService;

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<Page<HomeworkModel>> GetAllHomeworksAsync(int skip = 0, int take = 15, Guid? groupId = null, Guid? lessonId = null, bool? activeOnly = null)
    {
        return await _homeworkService.GetHomeworksAsync(skip, take, groupId, lessonId, activeOnly);
    }

    [HttpGet("/Api/V1.0/Groups/{groupId}/Homeworks")]
    public async Task<Page<HomeworkModel>> GetHomeworksByGroupIdAsync(Guid groupId, int skip = 0, int take = 15, bool? activeOnly = null)
    {
        return await _homeworkService.GetHomeworksByGroupAsync(groupId, GetUserId(), GetUserRole(), skip, take, activeOnly);
    }

    [HttpGet("{homeworkId}")]
    public async Task<HomeworkDetailModel> GetHomeworkByIdAsync(Guid homeworkId)
    {
        return await _homeworkService.GetHomeworkByIdAsync(homeworkId, GetUserId(), GetUserRole());
    }

    [HttpGet("Teacher")]
    [Authorize(Roles = "Teacher")]
    public async Task<Page<HomeworkModel>> GetTeacherHomeworksAsync(int skip = 0, int take = 15, Guid? groupId = null, bool? activeOnly = null)
    {
        var teacherId = GetUserId();
        return await _homeworkService.GetHomeworksForTeacherAsync(teacherId, skip, take, groupId, activeOnly);
    }

    [HttpGet("Teacher/Groups/{groupId}")]
    [Authorize(Roles = "Teacher")]
    public async Task<Page<HomeworkModel>> GetTeacherHomeworksByGroupAsync(Guid groupId, int skip = 0, int take = 15, bool? activeOnly = null)
    {
        var teacherId = GetUserId();
        return await _homeworkService.GetHomeworksForTeacherAsync(teacherId, skip, take, groupId, activeOnly);
    }

    [EnableRateLimiting(RateLimitPolicies.Uploads)]
    [HttpPost]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<Guid> CreateHomeworkAsync([FromForm] CreateHomeworkForm form, [FromServices] IValidator<CreateHomeworkRequest> validator)
    {
        var teacherId = GetUserId();

        await using var fileStream = form.File?.OpenReadStream();
        await using var bannerStream = form.Banner?.OpenReadStream();

        var request = new CreateHomeworkRequest
        {
            Title = form.Title,
            Comment = form.Comment,
            Deadline = form.Deadline,
            GroupId = form.GroupId,
            LessonId = form.LessonId,
            File = fileStream,
            FileName = form.File?.FileName,
            FileLength = form.File?.Length ?? 0,
            Banner = bannerStream,
            BannerFileName = form.Banner?.FileName,
            BannerLength = form.Banner?.Length ?? 0,
        };

        await ValidateAsync(validator, request);
        return await _homeworkService.CreateHomeworkAsync(request, teacherId);
    }

    [EnableRateLimiting(RateLimitPolicies.Uploads)]
    [HttpPut("{homeworkId}")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task UpdateHomeworkAsync(Guid homeworkId, [FromForm] UpdateHomeworkForm form, [FromServices] IValidator<UpdateHomeworkRequest> validator)
    {
        await using var fileStream = form.File?.OpenReadStream();
        await using var bannerStream = form.Banner?.OpenReadStream();

        var request = new UpdateHomeworkRequest
        {
            Title = form.Title,
            Comment = form.Comment,
            Deadline = form.Deadline,
            LessonId = form.LessonId,
            File = fileStream,
            FileName = form.File?.FileName,
            FileLength = form.File?.Length ?? 0,
            Banner = bannerStream,
            BannerFileName = form.Banner?.FileName,
            BannerLength = form.Banner?.Length ?? 0,
        };

        await ValidateAsync(validator, request);
        await _homeworkService.UpdateHomeworkAsync(homeworkId, request, GetUserId(), GetUserRole());
    }

    [HttpDelete("{homeworkId}")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task DeleteHomeworkAsync(Guid homeworkId)
    {
        await _homeworkService.DeleteHomeworkAsync(homeworkId, GetUserId(), GetUserRole());
    }

    [HttpGet("{homeworkId}:Download")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> DownloadHomeworkFileAsync(Guid homeworkId)
    {
        var (stream, fileName) = await _homeworkService.DownloadHomeworkFileAsync(homeworkId, GetUserId(), GetUserRole());

        return File(stream, MimeTypeMap.GetMimeType(fileName), fileName);
    }

    [HttpGet("Submissions/{submissionId}:Download")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> DownloadSubmissionFileAsync(Guid submissionId)
    {
        var (stream, fileName) = await _homeworkService.DownloadSubmissionFileAsync(submissionId, GetUserId(), GetUserRole());

        return File(stream, MimeTypeMap.GetMimeType(fileName), fileName);
    }

    [HttpGet("{homeworkId}/MySubmission:Download")]
    [Authorize(Roles = "Student")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> DownloadMySubmissionFileAsync(Guid homeworkId)
    {
        var studentId = GetUserId();
        var (stream, fileName) = await _homeworkService.DownloadMySubmissionFileAsync(studentId, homeworkId);

        return File(stream, MimeTypeMap.GetMimeType(fileName), fileName);
    }

    [HttpGet("{homeworkId}/Submissions")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task<Page<HomeworkSubmissionModel>> GetSubmissionsAsync(Guid homeworkId, int skip = 0, int take = 15, SubmissionStatus? status = null)
    {
        return await _homeworkService.GetSubmissionsAsync(homeworkId, GetUserId(), GetUserRole(), skip, take, status);
    }

    [HttpPost("Submissions/{submissionId}:Grade")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task GradeSubmissionAsync(Guid submissionId, [FromBody] GradeSubmissionRequest request)
    {
        var teacherId = GetUserId();
        await _homeworkService.GradeSubmissionAsync(submissionId, request, teacherId, GetUserRole());
    }

    [HttpPost("Submissions/{submissionId}:Reject")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task RejectSubmissionAsync(Guid submissionId, [FromBody] RejectSubmissionRequest request)
    {
        var teacherId = GetUserId();
        await _homeworkService.RejectSubmissionAsync(submissionId, request, teacherId, GetUserRole());
    }

    [HttpDelete("Submissions/{submissionId}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task DeleteSubmissionAsync(Guid submissionId)
    {
        await _homeworkService.DeleteSubmissionAsync(submissionId, GetUserId());
    }

    [HttpGet("My")]
    [Authorize(Roles = "Student")]
    public async Task<Page<HomeworkModel>> GetMyHomeworksAsync(int skip = 0, int take = 15, bool? pendingOnly = null)
    {
        var studentId = GetUserId();
        return await _homeworkService.GetHomeworksForStudentAsync(studentId, skip, take, pendingOnly);
    }

    [HttpGet("{homeworkId}/MySubmission")]
    [Authorize(Roles = "Student")]
    public async Task<HomeworkSubmissionModel?> GetMySubmissionAsync(Guid homeworkId)
    {
        var studentId = GetUserId();
        return await _homeworkService.GetMySubmissionAsync(studentId, homeworkId);
    }

    [EnableRateLimiting(RateLimitPolicies.Uploads)]
    [HttpPost("{homeworkId}:Submit")]
    [Authorize(Roles = "Student")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<Guid> SubmitHomeworkAsync(Guid homeworkId, [FromForm] SubmitHomeworkForm form, [FromServices] IValidator<SubmitHomeworkRequest> validator)
    {
        var studentId = GetUserId();

        await using var fileStream = form.File?.OpenReadStream();

        var request = new SubmitHomeworkRequest
        {
            File = fileStream,
            FileName = form.File?.FileName,
            FileLength = form.File?.Length ?? 0,
            Note = form.Note,
        };

        await ValidateAsync(validator, request);
        return await _homeworkService.SubmitHomeworkAsync(studentId, homeworkId, request);
    }

}