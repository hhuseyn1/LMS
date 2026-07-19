using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IFacultyService
{
    Task<FacultyModel[]> GetFacultiesAsync();
    Task<Page<FacultyModel>> GetFacultiesPageAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false);
    Task<FacultyModel> GetFacultyByIdAsync(Guid facultyId);
    Task CreateFacultyAsync(CreateFacultyRequest request);
    Task UpdateFacultyAsync(Guid facultyId, UpdateFacultyRequest request);
    Task DeleteFacultyAsync(Guid facultyId);
}
