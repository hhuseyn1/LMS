using LMS.Application.Interfaces;
using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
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
        return await _homeworkService.GetHomeworksAsync(skip, take, groupId: groupId, activeOnly: activeOnly);
    }

    [HttpGet("{homeworkId}")]
    public async Task<HomeworkDetailModel> GetHomeworkByIdAsync(Guid homeworkId)
    {
        return await _homeworkService.GetHomeworkByIdAsync(homeworkId);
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

    [HttpPost]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    [Consumes("multipart/form-data")]
    public async Task<Guid> CreateHomeworkAsync([FromForm] CreateHomeworkRequest request)
    {
        var teacherId = GetUserId();
        return await _homeworkService.CreateHomeworkAsync(request, teacherId);
    }

    [HttpPut("{homeworkId}")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    [Consumes("multipart/form-data")]
    public async Task UpdateHomeworkAsync(Guid homeworkId, [FromForm] UpdateHomeworkRequest request)
    {
        await _homeworkService.UpdateHomeworkAsync(homeworkId, request);
    }

    [HttpDelete("{homeworkId}")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task DeleteHomeworkAsync(Guid homeworkId)
    {
        await _homeworkService.DeleteHomeworkAsync(homeworkId);
    }

    [HttpGet("{homeworkId}:Download")]
    public async Task<IActionResult> DownloadHomeworkFileAsync(Guid homeworkId)
    {
        var (stream, fileName) = await _homeworkService.DownloadHomeworkFileAsync(homeworkId);

        Response.Headers.Append("Content-Disposition", $"attachment; filename=\"{fileName}\"");

        return File(stream, GetContentType(fileName), fileName);
    }

    [HttpGet("Submissions/{submissionId}:Download")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task<IActionResult> DownloadSubmissionFileAsync(Guid submissionId)
    {
        var (stream, fileName) = await _homeworkService.DownloadSubmissionFileAsync(submissionId);

        return File(stream, GetContentType(fileName), fileName);
    }

    [HttpGet("{homeworkId}/MySubmission:Download")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> DownloadMySubmissionFileAsync(Guid homeworkId)
    {
        var studentId = GetUserId();
        var (stream, fileName) = await _homeworkService.DownloadMySubmissionFileAsync(studentId, homeworkId);

        return File(stream, GetContentType(fileName), fileName);
    }

    [HttpGet("{homeworkId}/Submissions")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task<Page<HomeworkSubmissionModel>> GetSubmissionsAsync(Guid homeworkId, int skip = 0, int take = 15, SubmissionStatus? status = null)
    {
        return await _homeworkService.GetSubmissionsAsync(homeworkId, skip, take, status);
    }

    [HttpPost("Submissions/{submissionId}:Grade")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task GradeSubmissionAsync(Guid submissionId, [FromBody] GradeSubmissionRequest request)
    {
        var teacherId = GetUserId();
        await _homeworkService.GradeSubmissionAsync(submissionId, request, teacherId);
    }

    [HttpPost("Submissions/{submissionId}:Reject")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task RejectSubmissionAsync(Guid submissionId, [FromBody] RejectSubmissionRequest request)
    {
        var teacherId = GetUserId();
        await _homeworkService.RejectSubmissionAsync(submissionId, request, teacherId);
    }

    [HttpDelete("Submissions/{submissionId}")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task DeleteSubmissionAsync(Guid submissionId)
    {
        await _homeworkService.DeleteSubmissionAsync(submissionId);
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

    [HttpPost("{homeworkId}:Submit")]
    [Authorize(Roles = "Student")]
    [Consumes("multipart/form-data")]
    public async Task<Guid> SubmitHomeworkAsync(Guid homeworkId, [FromForm] SubmitHomeworkRequest request)
    {
        var studentId = GetUserId();
        return await _homeworkService.SubmitHomeworkAsync(studentId, homeworkId, request);
    }

    private static string GetContentType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        return extension switch
        {
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".ppt" => "application/vnd.ms-powerpoint",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ".txt" => "text/plain",
            ".zip" => "application/zip",
            ".rar" => "application/x-rar-compressed",
            ".7z" => "application/x-7z-compressed",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".mp4" => "video/mp4",
            ".mp3" => "audio/mpeg",
            _ => "application/octet-stream"
        };
    }
}