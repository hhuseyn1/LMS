using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/Faculties")]
[Authorize]
public class FacultiesController(IFacultyService facultyService) : BaseApiController
{
    private readonly IFacultyService _facultyService = facultyService;

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<FacultyModel[]> GetFacultiesAsync()
    {
        return await _facultyService.GetFacultiesAsync();
    }

    [HttpGet("Page")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<Page<FacultyModel>> GetFacultiesPageAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false)
    {
        return await _facultyService.GetFacultiesPageAsync(skip, take, filterBy, filterValue, orderBy, isDescending);
    }

    [HttpGet("{facultyId:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<FacultyModel> GetFacultyByIdAsync(Guid facultyId)
    {
        return await _facultyService.GetFacultyByIdAsync(facultyId);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task CreateFacultyAsync(CreateFacultyRequest request)
    {
        await _facultyService.CreateFacultyAsync(request);
    }

    [HttpPut("{facultyId:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task UpdateFacultyAsync(Guid facultyId, UpdateFacultyRequest request)
    {
        await _facultyService.UpdateFacultyAsync(facultyId, request);
    }

    [HttpDelete("{facultyId:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task DeleteFacultyAsync(Guid facultyId)
    {
        await _facultyService.DeleteFacultyAsync(facultyId);
    }
}
