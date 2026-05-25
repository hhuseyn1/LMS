using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IStudentCommentService
{
    Task<StudentCommentModel[]> GetCommentsAsync(Guid studentId);
    Task<StudentCommentModel> AddCommentAsync(Guid studentId, CreateStudentCommentRequest request, Guid teacherId);
}
