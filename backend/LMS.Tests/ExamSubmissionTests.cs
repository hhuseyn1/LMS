using LMS.Application.Interfaces;
using LMS.Application.Validators.Exam;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace LMS.Tests;

public class ExamSubmissionTests : IDisposable
{
    private readonly FailingSaves _failingSaves = new();
    private readonly RecordingFileStorage _storage = new();
    private readonly ApplicationDbContext _context;
    private readonly ExamService _service;
    private readonly Teacher _teacher = new("Ada", "L", "ada@example.com", "x") { Id = Guid.NewGuid() };
    private readonly Student _student = new("Sam", "S", "sam@example.com", "x") { Id = Guid.NewGuid() };
    private readonly Exam _exam;

    public ExamSubmissionTests()
    {
        _context = TestDatabase.Create(_failingSaves);
        _service = new ExamService(_context, _storage, Ignore<IEmailService>.Instance,
            Ignore<ITrackEnrollmentService>.Instance, Ignore<IAccessService>.Instance, NullLogger<ExamService>.Instance);

        var group = new Group("Group A") { Id = Guid.NewGuid() };
        group.Teachers.Add(_teacher);
        _student.GroupId = group.Id;
        _exam = new Exam("Final", group.Id, DateTime.UtcNow.AddDays(1), _teacher.Id) { Id = Guid.NewGuid() };

        _context.AddRange(group, _teacher, _student, _exam);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    private Task<Guid> Submit(string fileName) =>
        _service.SubmitExamAsync(_student.Id, _exam.Id, new MemoryStream([1, 2, 3]), fileName, null);

    private Task<ExamSubmission> Saved(Guid id) => _context.ExamSubmissions.AsNoTracking().SingleAsync(s => s.Id == id);

    [Fact]
    public async Task GradeForAReplacedFile_IsRefused()
    {
        var id = await Submit("first.pdf");
        await Submit("second.pdf");

        await Assert.ThrowsAsync<ParameterValidationException>(() =>
            _service.GradeExamSubmissionAsync(id, new GradeExamSubmissionRequest { Grade = 10, FileVersion = 1 }, _teacher.Id));
        Assert.Null((await Saved(id)).Grade);

        await _service.GradeExamSubmissionAsync(id, new GradeExamSubmissionRequest { Grade = 10, FileVersion = 2 }, _teacher.Id);
        Assert.Equal(10, (await Saved(id)).Grade);
    }

    [Fact]
    public void GradeWithoutAFileVersion_IsInvalid()
    {
        var result = new GradeExamSubmissionRequestValidator().Validate(new GradeExamSubmissionRequest { Grade = 10 });

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GradeExamSubmissionRequest.FileVersion));
    }

    [Fact]
    public async Task ReplacingAFile_DeletesTheOldOneAfterSaving()
    {
        var id = await Submit("first.pdf");
        await Submit("second.pdf");

        Assert.Equal([_storage.Stored[0]], _storage.Deleted);
        Assert.Equal(_storage.Stored[1], (await Saved(id)).FilePath);
    }

    [Fact]
    public async Task WhenTheSaveFails_TheOldFileStaysAndTheNewOneIsRemoved()
    {
        var id = await Submit("first.pdf");

        _failingSaves.Enabled = true;
        await Assert.ThrowsAsync<DbUpdateException>(() => Submit("second.pdf"));

        Assert.Equal([_storage.Stored[1]], _storage.Deleted);
        Assert.Equal(_storage.Stored[0], (await Saved(id)).FilePath);
    }

    public void Dispose() => _context.Dispose();
}
