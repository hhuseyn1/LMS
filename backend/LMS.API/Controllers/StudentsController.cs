using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.API.Configs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Students")]
[Authorize]
public class StudentsController(
    IStudentService studentService,
    ITranscriptPdfService transcriptPdfService,
    ITrackEnrollmentService trackEnrollmentService) : BaseApiController
{
    private readonly IStudentService _studentService = studentService;
    private readonly ITranscriptPdfService _transcriptPdfService = transcriptPdfService;
    private readonly ITrackEnrollmentService _trackEnrollmentService = trackEnrollmentService;

    [HttpGet("MyStudents")]
    [Authorize(Roles = "Teacher")]
    public async Task<StudentModel[]> GetMyStudentsAsync()
    {
        return await _studentService.GetMyStudentsAsync(GetUserId());
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<Page<StudentModel>> GetAllStudentsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false, Guid? facultyId = null)
    {
        return await _studentService.GetStudentsAsync(skip, take, filterBy, filterValue, orderBy, isDescending, facultyId);
    }

    [EnableRateLimiting(RateLimitPolicies.Expensive)]
    [HttpGet("Rankings/Group/{groupId:guid}")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task<StudentRankingModel[]> GetGroupRankingAsync(Guid groupId)
    {
        return await _studentService.GetGroupRankingForCallerAsync(groupId, GetUserId(), GetUserRole());
    }

    [EnableRateLimiting(RateLimitPolicies.Expensive)]
    [HttpGet("Rankings/Faculty/{facultyId:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<StudentRankingModel[]> GetFacultyRankingAsync(Guid facultyId)
    {
        return await _studentService.GetFacultyRankingAsync(facultyId);
    }

    [EnableRateLimiting(RateLimitPolicies.Expensive)]
    [HttpGet("Me/Rankings")]
    [Authorize(Roles = "Student")]
    public async Task<MyRankingModel> GetMyRankingAsync()
    {
        return await _studentService.GetMyRankingAsync(GetUserId());
    }

    [EnableRateLimiting(RateLimitPolicies.Expensive)]
    [HttpGet("Me/Rankings/Group")]
    [Authorize(Roles = "Student")]
    public async Task<StudentRankingModel[]> GetMyGroupRankingAsync()
    {
        return await _studentService.GetMyGroupRankingAsync(GetUserId());
    }

    [EnableRateLimiting(RateLimitPolicies.Expensive)]
    [HttpGet("Me/Rankings/Faculty")]
    [Authorize(Roles = "Student")]
    public async Task<StudentRankingModel[]> GetMyFacultyRankingAsync()
    {
        return await _studentService.GetMyFacultyRankingAsync(GetUserId());
    }

    [HttpGet("Me/PointsHistory")]
    [Authorize(Roles = "Student")]
    public async Task<PointsHistoryItemModel[]> GetMyPointsHistoryAsync()
    {
        return await _studentService.GetPointsHistoryAsync(GetUserId());
    }

    [EnableRateLimiting(RateLimitPolicies.Expensive)]
    [HttpGet("Watchlist")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<Page<StudentWatchlistItemModel>> GetWatchlistAsync([FromQuery] Guid? groupId = null, int skip = 0, int take = 15)
    {
        return await _studentService.GetWatchlistAsync(groupId, skip, take);
    }

    [EnableRateLimiting(RateLimitPolicies.Expensive)]
    [HttpGet("Watchlist/MyStudents")]
    [Authorize(Roles = "Teacher")]
    public async Task<Page<StudentWatchlistItemModel>> GetTeacherWatchlistAsync(int skip = 0, int take = 15)
    {
        return await _studentService.GetTeacherWatchlistAsync(GetUserId(), skip, take);
    }

    [HttpGet("{studentId}")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task<StudentModel> GetStudentByIdAsync(Guid studentId)
    {
        return await _studentService.GetStudentByIdAsync(studentId, GetUserId(), GetUserRole());
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    public async Task CreateStudentAsync([FromBody] CreateStudentRequest request)
    {
        await _studentService.CreateStudentAsync(request, GetUserId());
    }

    [HttpPut("{studentId}")]
    [Authorize(Roles = "Admin,Manager,Student")]
    public async Task UpdateStudentAsync(Guid studentId, UpdateStudentRequest request)
    {
        await _studentService.UpdateStudentAsync(studentId, request, GetUserId(), GetUserRole());
    }

    [HttpDelete("{studentId}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task DeleteStudentAsync(Guid studentId, [FromQuery] bool cancelPendingPayments = false, [FromQuery] string? reason = null)
    {
        await _studentService.DeleteStudentAsync(studentId, GetUserId(), cancelPendingPayments, reason);
    }

    [HttpPost("/Api/V1.0/Students:Reactivate")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task ReactivateStudentAsync([FromBody] ReactivateStudentRequest request)
    {
        await _studentService.ReactivateStudentAsync(request.Email!, request.NewPassword!);
    }

    [HttpPost("{studentId}/Groups/{groupId}:Assign")]
    [Authorize(Roles = "Admin,Manager")]
    public Task AssignStudentToGroup(Guid studentId, Guid groupId)
    {
        return _studentService.AssignStudentToGroupAsync(studentId, groupId);
    }

    [HttpDelete("{studentId}/Groups:Remove")]
    [Authorize(Roles = "Admin,Manager")]
    public Task RemoveStudentFromGroup(Guid studentId)
    {
        return _studentService.RemoveStudentFromGroupAsync(studentId);
    }

    [HttpPost("{studentId}/Graduation")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task RecordGraduationAsync(Guid studentId)
    {
        await _studentService.RecordGraduationAsync(studentId);

        await _trackEnrollmentService.CreateGraduationSnapshotAsync(studentId);
    }

    [HttpGet("{studentId}/GradeHistory")]
    [Authorize(Roles = "Admin,Manager")]
    public Task<GradeAuditModel[]> GetGradeHistoryAsync(Guid studentId)
    {
        return _studentService.GetGradeHistoryAsync(studentId);
    }

    [HttpGet("{studentId}/GroupHistory")]
    [Authorize(Roles = "Admin,Manager")]
    public Task<GroupHistoryItemModel[]> GetGroupHistoryAsync(Guid studentId)
    {
        return _studentService.GetGroupHistoryAsync(studentId);
    }

    [HttpGet("{studentId}/GraduationSnapshot")]
    [Authorize(Roles = "Admin,Manager")]
    public Task<GraduationSnapshotModel> GetGraduationSnapshotAsync(Guid studentId)
    {
        return _studentService.GetGraduationSnapshotAsync(studentId);
    }

    [HttpGet("Me/GraduationSnapshot")]
    [Authorize(Roles = "Student")]
    public Task<GraduationSnapshotModel> GetMyGraduationSnapshotAsync()
    {
        return _studentService.GetGraduationSnapshotAsync(GetUserId());
    }

    [EnableRateLimiting(RateLimitPolicies.Expensive)]
    [HttpGet("{studentId}/Transcript.pdf")]
    [Authorize(Roles = "Admin,Manager")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<FileContentResult> DownloadTranscriptPdfAsync(Guid studentId)
    {
        var pdf = await _transcriptPdfService.GenerateTranscriptAsync(studentId);
        return File(pdf, "application/pdf", $"transcript-{studentId}.pdf");
    }
}
