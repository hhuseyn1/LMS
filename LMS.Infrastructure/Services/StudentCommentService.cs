using LMS.Application.Helpers;
using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Services;

public class StudentCommentService(ApplicationDbContext context) : IStudentCommentService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<StudentCommentModel[]> GetCommentsAsync(Guid studentId)
    {
        _ = await _context.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        return await _context.StudentComments
            .AsNoTracking()
            .Where(c => c.StudentId == studentId)
            .OrderByDescending(c => c.Created)
            .Select(c => new StudentCommentModel
            {
                Id = c.Id,
                StudentId = c.StudentId,
                TeacherId = c.TeacherId,
                TeacherFullName = c.Teacher.Name + " " + c.Teacher.Surname,
                Content = c.Content,
                CreatedAt = BakuTimeConverter.ToBaku(c.Created)
            })
            .ToArrayAsync();
    }

    public async Task<StudentCommentModel> AddCommentAsync(Guid studentId, CreateStudentCommentRequest request, Guid teacherId)
    {
        _ = await _context.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new StudentNotFoundException(studentId);

        var teacher = await _context.Teachers.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == teacherId)
            ?? throw new UnauthorizedAccessException("Teacher not found.");

        if (string.IsNullOrWhiteSpace(request.Content))
            throw new ParameterValidationException("Content", "Comment content cannot be empty.");

        var comment = new StudentComment
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            TeacherId = teacherId,
            Content = request.Content.Trim(),
            Created = DateTime.UtcNow
        };

        _context.StudentComments.Add(comment);
        await _context.SaveChangesAsync();

        return new StudentCommentModel
        {
            Id = comment.Id,
            StudentId = comment.StudentId,
            TeacherId = comment.TeacherId,
            TeacherFullName = $"{teacher.Name} {teacher.Surname}",
            Content = comment.Content,
            CreatedAt = BakuTimeConverter.ToBaku(comment.Created)
        };
    }
}
