using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface ICourseService
{
    Task<CourseModel[]> GetCoursesAsync();
    Task<CourseModel> GetCourseByIdAsync(Guid courseId);
    Task CreateCourseAsync(CreateCourseRequest request);
    Task UpdateCourseAsync(Guid courseId, UpdateCourseRequest request);
    Task DeleteCourseAsync(Guid courseId);
}
