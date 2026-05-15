using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IFacultyService
{
    Task<FacultyModel[]> GetFacultiesAsync();
    Task<FacultyModel> GetFacultyByIdAsync(Guid facultyId);
    Task CreateFacultyAsync(CreateFacultyRequest request);
    Task UpdateFacultyAsync(Guid facultyId, UpdateFacultyRequest request);
    Task DeleteFacultyAsync(Guid facultyId);
}
