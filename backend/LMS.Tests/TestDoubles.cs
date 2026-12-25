using LMS.Application.Interfaces;
using LMS.Application.Services;
using LMS.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Reflection;

namespace LMS.Tests;

/// <summary>Keeps stored paths in memory and notes the order of writes and deletes.</summary>
internal sealed class RecordingFileStorage : IFileStorageService
{
    public List<string> Stored { get; } = [];
    public List<string> Deleted { get; } = [];
    public string DefaultHomeworkBannerPath => "/banner.png";

    public Task<string> SaveAsync(Stream content, string folder, string originalFileName, CancellationToken ct = default)
    {
        var path = $"{folder}/{Stored.Count}-{originalFileName}";
        Stored.Add(path);
        return Task.FromResult(path);
    }

    public void Delete(string storedPath) => Deleted.Add(storedPath);
    public Stream OpenRead(string storedPath) => throw new NotSupportedException();
    public bool Exists(string storedPath) => Stored.Contains(storedPath) && !Deleted.Contains(storedPath);
}

/// <summary>Makes the next save fail, as a lost database connection would.</summary>
internal sealed class FailingSaves : SaveChangesInterceptor
{
    public bool Enabled { get; set; }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
        Enabled ? throw new DbUpdateException("Save failed.") : base.SavingChangesAsync(eventData, result, cancellationToken);
}

/// <summary>Stands in for a dependency the test does not care about: every call completes and returns nothing.</summary>
internal class Ignore<T> : DispatchProxy where T : class
{
    public static T Instance => Create<T, Ignore<T>>();

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
        targetMethod!.ReturnType == typeof(Task) ? Task.CompletedTask : null;
}

internal static class TestDatabase
{
    public static ApplicationDbContext Create(params IInterceptor[] interceptors) => new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptors)
            .Options);
}
