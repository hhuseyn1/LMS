using LMS.Application.Constants;
using LMS.Application.Interfaces;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.API.Configs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Exams")]
[Authorize]
public class ExamsController(IExamService examService) : BaseApiController
{
    private readonly IExamService _examService = examService;

    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<Guid> CreateExamAsync([FromBody] CreateExamRequest request)
    {
        var userId = GetUserId();
        return await _examService.CreateExamAsync(request, userId);
    }

    [HttpGet("{examId:guid}")]
    public async Task<ExamModel> GetExamByIdAsync(Guid examId)
    {
        return await _examService.GetExamByIdAsync(examId, GetUserId());
    }

    [HttpGet("Group/{groupId:guid}")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task<Page<ExamModel>> GetExamsForGroupAsync(Guid groupId, int skip = 0, int take = 15)
    {
        return await _examService.GetExamsForGroupAsync(groupId, GetUserId(), GetUserRole(), skip, take);
    }

    [HttpGet("Teacher")]
    [Authorize(Roles = "Teacher")]
    public async Task<Page<ExamModel>> GetExamsForTeacherAsync(int skip = 0, int take = 15, Guid? groupId = null)
    {
        var teacherId = GetUserId();
        return await _examService.GetExamsForTeacherAsync(teacherId, skip, take, groupId);
    }

    [HttpGet("Student")]
    [Authorize(Roles = "Student")]
    public async Task<Page<ExamModel>> GetExamsForStudentAsync(int skip = 0, int take = 15)
    {
        var studentId = GetUserId();
        return await _examService.GetExamsForStudentAsync(studentId, skip, take);
    }

    [EnableRateLimiting(RateLimitPolicies.Uploads)]
    [HttpPost("{examId:guid}/ProjectGuide")]
    [Authorize(Roles = "Teacher")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task UploadExamProjectGuideAsync(Guid examId, IFormFile file)
    {
        if (file is null || file.Length == 0)
            throw new ParameterValidationException(nameof(file));

        await using var stream = file.OpenReadStream();
        await _examService.UploadExamProjectGuideAsync(examId, stream, file.FileName, file.ContentType, GetUserId());
    }

    [HttpGet("{examId:guid}/ProjectGuide")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<FileStreamResult> DownloadExamProjectGuideAsync(Guid examId)
    {
        var (fileStream, fileName, _) = await _examService.DownloadExamGuideAsync(examId, GetUserId());

        return File(fileStream, "application/octet-stream", fileName);
    }

    [HttpGet("{examId:guid}/Submissions")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task<Page<ExamSubmissionModel>> GetExamSubmissionsAsync(Guid examId, int skip = 0, int take = 15)
    {
        return await _examService.GetExamSubmissionsAsync(examId, GetUserId(), skip, take);
    }

    [HttpGet("MySubmissions")]
    [Authorize(Roles = "Student")]
    public async Task<Page<ExamSubmissionModel>> GetMyExamSubmissionsAsync(int skip = 0, int take = 15)
    {
        return await _examService.GetExamSubmissionsForStudentAsync(GetUserId(), skip, take);
    }

    [HttpGet("Submissions/Student/{studentId:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<Page<ExamSubmissionModel>> GetExamSubmissionsForStudentAsync(Guid studentId, int skip = 0, int take = 15)
    {
        return await _examService.GetExamSubmissionsForStudentAsync(studentId, skip, take);
    }

    [HttpGet("{examId:guid}/Submissions/{studentId:guid}/Attempts")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task<ExamSubmissionModel[]> GetExamAttemptsAsync(Guid examId, Guid studentId)
    {
        return await _examService.GetExamAttemptsAsync(examId, studentId, GetUserId());
    }

    [HttpGet("{examId:guid}/MyAttempts")]
    [Authorize(Roles = "Student")]
    public async Task<ExamSubmissionModel[]> GetMyExamAttemptsAsync(Guid examId)
    {
        return await _examService.GetExamAttemptsAsync(examId, GetUserId(), GetUserId());
    }

    [EnableRateLimiting(RateLimitPolicies.Uploads)]
    [HttpPost("{examId:guid}/Submissions")]
    [Authorize(Roles = "Student")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<Guid> SubmitExamAsync(Guid examId, IFormFile file, [FromForm] string? note)
    {
        if (file is null || file.Length == 0)
            throw new ParameterValidationException(nameof(file));
        if (note is not null && note.Length > FieldLimits.SubmissionNote)
            throw new ParameterValidationException(nameof(note), $"The note can be at most {FieldLimits.SubmissionNote} characters.");

        await using var stream = file.OpenReadStream();
        return await _examService.SubmitExamAsync(GetUserId(), examId, stream, file.FileName, note);
    }

    [HttpPut("Submissions/{submissionId:guid}/Grade")]
    [Authorize(Roles = "Teacher")]
    public Task GradeExamSubmissionAsync(Guid submissionId, [FromBody] GradeExamSubmissionRequest request)
    {
        return _examService.GradeExamSubmissionAsync(submissionId, request, GetUserId());
    }

    [HttpGet("Submissions/{submissionId:guid}/File")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<FileStreamResult> DownloadSubmissionFileAsync(Guid submissionId)
    {
        var (fileStream, fileName) = await _examService.DownloadExamSubmissionAsync(submissionId, GetUserId());
        return File(fileStream, "application/octet-stream", fileName);
    }

    [HttpDelete("Submissions/{submissionId:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task ResetExamSubmissionAsync(Guid submissionId, [FromQuery] bool confirm = false)
    {
        await _examService.ResetExamSubmissionAsync(submissionId, confirm, GetUserId());
    }

    [HttpDelete("MySubmissions/{submissionId:guid}")]
    [Authorize(Roles = "Student")]
    public async Task DeleteMySubmissionAsync(Guid submissionId)
    {
        await _examService.DeleteMySubmissionAsync(GetUserId(), submissionId);
    }
}
