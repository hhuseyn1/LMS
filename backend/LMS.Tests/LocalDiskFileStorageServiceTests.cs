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

    [Theory]
    [InlineData(@"C:\work\answer.txt", "answer.txt")]
    [InlineData(@"..\..\other\answer.txt", "answer.txt")]
    [InlineData("answer\\", null)]
    [InlineData("..", null)]
    [InlineData(@"notes\..", null)]
    public async Task UploadedNames_WithBackslashesOrParentSegments_AreReducedToAPlainName(string uploaded, string? expected)
    {
        if (expected is null)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => _storage.SaveAsync(new MemoryStream([1]), "uploads/submissions", uploaded));
            return;
        }

        var path = await _storage.SaveAsync(new MemoryStream([1]), "uploads/submissions", uploaded);

        Assert.EndsWith("/" + expected, path);
        Assert.DoesNotContain('\\', path);
    }

    [Fact]
    public async Task FileSavedWithBackslashesInItsName_IsTheFileReadBackAndDeleted()
    {
        var other = await _storage.SaveAsync(new MemoryStream([9]), "uploads/homeworks", "other.txt");
        var path = await _storage.SaveAsync(new MemoryStream([1, 2, 3]), "uploads/submissions", @"folder\sub\answer.txt");

        await using (var stream = _storage.OpenRead(path))
        {
            using var content = new MemoryStream();
            await stream.CopyToAsync(content);
            Assert.Equal([1, 2, 3], content.ToArray());
        }

        _storage.Delete(path);

        Assert.False(_storage.Exists(path));
        Assert.True(_storage.Exists(other));
    }

    [Fact]
    public async Task LongNames_AreShortenedAndKeepTheirExtension()
    {
        var path = await _storage.SaveAsync(new MemoryStream([1]), "uploads/submissions", new string('ə', 300) + ".pdf");

        Assert.EndsWith(".pdf", path);
        Assert.True(_storage.Exists(path));
    }

    [Fact]
    public async Task StoredPaths_WithBackslashesOrParentSegments_AreRefused()
    {
        var path = await _storage.SaveAsync(new MemoryStream([1]), "uploads/submissions", "answer.txt");
        var folder = path[..path.LastIndexOf('/')];

        foreach (var stored in new[] { path.Replace('/', '\\'), $"{folder}/x/../answer.txt" })
        {
            Assert.False(_storage.Exists(stored));
            Assert.Throws<FileNotFoundException>(() => _storage.OpenRead(stored));
            _storage.Delete(stored);
        }

        Assert.True(_storage.Exists(path));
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
