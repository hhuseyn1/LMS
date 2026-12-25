using LMS.Application.Interfaces;
using LMS.Domain.Entities;
using LMS.Domain.Exceptions;
using LMS.Domain.Models.Requests;
using LMS.Infrastructure.Context;
using LMS.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LMS.Tests;

public class AccountAccessTests : IDisposable
{
    private readonly ApplicationDbContext _context = TestDatabase.Create();
    private readonly IDistributedCache _cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
    private readonly Teacher _teacher = new("Ada", "L", "ada@example.com", "x") { Id = Guid.NewGuid() };
    private readonly Group _group = new("Group A") { Id = Guid.NewGuid() };

    public AccountAccessTests()
    {
        _group.Teachers.Add(_teacher);
        _context.AddRange(_group, _teacher);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task SessionValidator_AcceptsOnlySessionsThatExist()
    {
        var session = new Session { Id = Guid.NewGuid(), UserId = _teacher.Id, Expires = DateTime.UtcNow.AddDays(1) };
        _context.Entry(session).State = EntityState.Added;
        await _context.SaveChangesAsync();
        var validator = new SessionValidator(_context, _cache);

        Assert.True(await validator.IsActiveAsync(session.Id));
        Assert.False(await validator.IsActiveAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task QuizHost_LosesAccessWhenTakenOffTheGroup()
    {
        var quiz = new Quiz("Quiz", "Topic", _group.Id, _teacher.Id) { Id = Guid.NewGuid() };
        var session = new QuizSession { Id = Guid.NewGuid(), QuizId = quiz.Id, TeacherId = _teacher.Id };
        _context.AddRange(quiz, session);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
        var service = new QuizService(_context);

        await service.EnsureHostAsync(session.Id, _teacher.Id);

        (await _context.Groups.Include(group => group.Teachers).SingleAsync()).Teachers.Clear();
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        await Assert.ThrowsAsync<ForbiddenException>(() => service.EnsureHostAsync(session.Id, _teacher.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => service.NextQuestionAsync(session.Id, _teacher.Id));
    }

    [Fact]
    public async Task QuizUpdates_SkipBlockedStudents()
    {
        var sessionId = Guid.NewGuid();
        var playing = new QuizParticipant { Id = Guid.NewGuid(), SessionId = sessionId, StudentId = Guid.NewGuid() };
        var blocked = new QuizParticipant { Id = Guid.NewGuid(), SessionId = sessionId, StudentId = Guid.NewGuid(), IsBlocked = true };
        _context.AddRange(playing, blocked);
        await _context.SaveChangesAsync();

        Assert.Equal([playing.StudentId], await new QuizService(_context).GetActivePlayerIdsAsync(sessionId));
    }

    [Fact]
    public async Task EditingALesson_NeedsTheLessonsOwnGroup()
    {
        var otherGroup = new Group("Group B") { Id = Guid.NewGuid() };
        var lesson = new Lesson { Id = Guid.NewGuid(), GroupId = _group.Id, MainTeacherId = _teacher.Id, RoomId = 1 };
        _context.AddRange(otherGroup, lesson);
        await _context.SaveChangesAsync();
        var service = new LessonService(_context, Ignore<IGroupService>.Instance, Ignore<IAccessService>.Instance);

        var error = await Assert.ThrowsAsync<ParameterValidationException>(() => service.OverrideLessonAsync(
            new OverrideLessonRequest { LessonId = lesson.Id, GroupId = otherGroup.Id, MainTeacherId = _teacher.Id, RoomId = 1 }));
        Assert.Contains("another group", error.ToString());
    }

    public void Dispose() => _context.Dispose();
}
