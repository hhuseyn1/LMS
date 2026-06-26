using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class FacultyService(ApplicationDbContext context) : IFacultyService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<FacultyModel[]> GetFacultiesAsync()
    {
        return await _context.Faculties
            .AsNoTracking()
            .OrderBy(f => f.Name)
            .Select(f => new FacultyModel
            {
                Id = f.Id,
                Name = f.Name,
                BasePrice = f.BasePrice,
                GroupCount = f.Groups.Count,
                Created = BakuTimeConverter.ToBaku(f.Created)
            })
            .ToArrayAsync();
    }

    public async Task<FacultyModel> GetFacultyByIdAsync(Guid facultyId)
    {
        var faculty = await _context.Faculties
            .AsNoTracking()
            .Where(f => f.Id == facultyId)
            .Select(f => new FacultyModel
            {
                Id = f.Id,
                Name = f.Name,
                BasePrice = f.BasePrice,
                GroupCount = f.Groups.Count,
                Created = BakuTimeConverter.ToBaku(f.Created)
            })
            .FirstOrDefaultAsync()
            ?? throw new FacultyNotFoundException(facultyId);

        return faculty;
    }

    public async Task CreateFacultyAsync(CreateFacultyRequest request)
    {
        var faculty = new Faculty(request.Name!);
        _context.Faculties.Add(faculty);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateFacultyAsync(Guid facultyId, UpdateFacultyRequest request)
    {
        var faculty = await _context.Faculties.FirstOrDefaultAsync(f => f.Id == facultyId)
            ?? throw new FacultyNotFoundException(facultyId);

        if (!string.IsNullOrWhiteSpace(request.Name))
            faculty.Name = request.Name;

        faculty.BasePrice = request.BasePrice;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteFacultyAsync(Guid facultyId)
    {
        var deleted = await _context.Faculties
            .Where(f => f.Id == facultyId)
            .ExecuteDeleteAsync();

        if (deleted == 0)
            throw new FacultyNotFoundException(facultyId);
    }
}
