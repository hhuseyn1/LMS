using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface ITeacherService
{
    Task<Page<TeacherModel>> GetTeachersAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false);
    Task<TeacherModel> GetTeacherByIdAsync(Guid teacherId);
    Task CreateTeacherAsync(CreateTeacherRequest request);
    Task UpdateTeacherAsync(Guid teacherId, UpdateTeacherRequest request);

    Task UpdateProfileAsync(Guid teacherUserId, UpdateTeacherProfileRequest request);

    Task DeleteTeacherAsync(Guid teacherId);
}
