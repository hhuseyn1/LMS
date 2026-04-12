using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[ApiController]
[Route("Api/V1.0/Attendance")]
public class AttendanceController(IAttendanceService attendanceService) : BaseApiController
{
    private readonly IAttendanceService _attendanceService = attendanceService;

    [HttpGet("Teacher/{teacherId}/Lessons")]
    [Authorize(Roles = "Teacher,Manager,Admin")]
    public async Task<TeacherLessonCardModel[]> GetLessonsByDate(Guid teacherId, [FromQuery] DateOnly date)
    {
        return await _attendanceService.GetLessonsByDateAsync(teacherId, date);
    }

    [HttpGet("Lesson/{lessonId}/Details")]
    [Authorize(Roles = "Teacher,Manager,Admin")]
    public async Task<LessonAttendanceDetailsModel> GetLessonDetails(Guid lessonId)
    {
        return await _attendanceService.GetLessonDetailsAsync(lessonId);
    }

    [HttpPut("Lesson/{lessonId}/Topic")]
    [Authorize(Roles = "Teacher,Manager,Admin")]
    public async Task UpdateLessonTopic(Guid lessonId, [FromBody] UpdateLessonTopicRequest request)
    {
        await _attendanceService.UpdateLessonTopicAsync(lessonId, request.Topic ?? string.Empty);
    }

    [HttpPut("Lesson/{lessonId}/Student/{studentId}")]
    [Authorize(Roles = "Teacher,Manager,Admin")]
    public async Task UpdateStudentAttendance(Guid lessonId, Guid studentId, [FromBody] UpdateStudentAttendanceRequest request)
    {
        var enforceConductingTeacherValidation = !(User.IsInRole("Admin") || User.IsInRole("Manager"));
        await _attendanceService.UpdateStudentAttendanceAsync(lessonId, studentId, request, GetUserId(), enforceConductingTeacherValidation);
    }

    [HttpGet("Student/{studentId}/History")]
    [Authorize(Roles = "Student,Manager,Admin")]
    public async Task<StudentAttendanceHistoryItemModel[]> GetStudentHistory(Guid studentId)
    {
        return await _attendanceService.GetStudentAttendanceHistoryAsync(studentId);
    }
}
