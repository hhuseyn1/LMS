using LMS.Application.Services;
using LMS.Domain.Entities;
using LMS.Domain.Enums;
using LMS.Domain.Exceptions;
using LMS.Domain.Models.Requests;
using LMS.Application.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace LMS.Tests;

public class HomeworkAccessTests : IDisposable
{
    private readonly ApplicationDbContext _context = new(
        new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly HomeworkService _service;
    private readonly Homework _homework;
    private readonly HomeworkSubmission _submission;

    public HomeworkAccessTests()
    {
        _service = new HomeworkService(_context, new NoFileStorage(), new AccessService(_context));

        var group = new Group("Group A") { Id = Guid.NewGuid() };
        _homework = new Homework("Essay", null, DateTime.UtcNow.AddDays(1), "file.txt", group.Id, Guid.NewGuid(), null) { Id = Guid.NewGuid() };
        _submission = new HomeworkSubmission(_homework.Id, Guid.NewGuid(), "answer.txt", null) { Id = Guid.NewGuid() };

        _context.AddRange(group, _homework, _submission);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    // A deleted teacher has no row in the teachers table but may still hold a valid token.
    [Fact]
    public async Task TeacherWithoutAnAccount_CannotChangeHomeworkOrSubmissions()
    {
        var teacherId = Guid.NewGuid();

        await Assert.ThrowsAsync<ForbiddenException>(() => _service.UpdateHomeworkAsync(_homework.Id, new UpdateHomeworkRequest { Title = "Changed" }, teacherId, Roles.Teacher));
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.DeleteHomeworkAsync(_homework.Id, teacherId, Roles.Teacher));
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.GradeSubmissionAsync(_submission.Id, new GradeSubmissionRequest { Point = 10 }, teacherId, Roles.Teacher));
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.RejectSubmissionAsync(_submission.Id, new RejectSubmissionRequest { Reason = "No" }, teacherId, Roles.Teacher));
    }

    [Fact]
    public async Task Manager_CanStillUpdateHomework()
    {
        await _service.UpdateHomeworkAsync(_homework.Id, new UpdateHomeworkRequest { Title = "Changed" }, Guid.NewGuid(), Roles.Manager);

        Assert.Equal("Changed", (await _context.Homeworks.AsNoTracking().SingleAsync()).Title);
    }

    public void Dispose() => _context.Dispose();

    private sealed class NoFileStorage : IFileStorageService
    {
        public string DefaultHomeworkBannerPath => "/banner.png";
        public Task<string> SaveAsync(Stream content, string folder, string originalFileName, CancellationToken ct = default) => throw new NotSupportedException();
        public void Delete(string storedPath) { }
        public Stream OpenRead(string storedPath) => throw new NotSupportedException();
        public bool Exists(string storedPath) => false;
    }
}
