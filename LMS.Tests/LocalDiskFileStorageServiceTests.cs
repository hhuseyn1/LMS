using LMS.API.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace LMS.Tests;

public class LocalDiskFileStorageServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "lms-tests-" + Guid.NewGuid().ToString("N"));
    private readonly LocalDiskFileStorageService _storage;

    public LocalDiskFileStorageServiceTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "wwwroot"));
        _storage = new LocalDiskFileStorageService(new TestEnvironment(_root));
    }

    [Fact]
    public async Task PrivateFolders_AreStoredOutsideTheWebRoot()
    {
        var path = await _storage.SaveAsync(new MemoryStream([1, 2, 3]), "uploads/submissions", "answer.txt");

        Assert.StartsWith("uploads/submissions/", path);
        Assert.True(_storage.Exists(path));
        Assert.Empty(Directory.GetFiles(Path.Combine(_root, "wwwroot"), "*", SearchOption.AllDirectories));
        Assert.Single(Directory.GetFiles(Path.Combine(_root, "App_Data", "private"), "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task PublicFolders_AreStoredUnderTheWebRoot()
    {
        var path = await _storage.SaveAsync(new MemoryStream([1]), "market-items", "item.png");

        Assert.StartsWith("/market-items/", path);
        Assert.Single(Directory.GetFiles(Path.Combine(_root, "wwwroot"), "*", SearchOption.AllDirectories));
    }

    [Theory]
    [InlineData("../../etc/passwd")]
    [InlineData("uploads/submissions/../../../secret.txt")]
    public void Paths_CannotEscapeTheStorageRoots(string stored)
    {
        Assert.False(File.Exists(Path.Combine(_root, "secret.txt")));
        Assert.False(_storage.Exists(stored));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    private sealed class TestEnvironment(string root) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = Path.Combine(root, "wwwroot");
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
