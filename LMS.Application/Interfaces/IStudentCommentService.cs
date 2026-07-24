using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IStudentCommentService
{
    Task<StudentCommentModel[]> GetCommentsAsync(Guid studentId, Guid? callerId = null, Roles? callerRole = null);
    Task<StudentCommentModel> AddCommentAsync(Guid studentId, CreateStudentCommentRequest request, Guid teacherId);
}
