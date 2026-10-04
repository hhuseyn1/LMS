using LMS.Application.Helpers;
using LMS.Domain.Exceptions;

namespace LMS.Tests;

public class ImageUploadHelperTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0];
    private static readonly byte[] Webp = "RIFF\0\0\0\0WEBP"u8.ToArray();

    [Theory]
    [InlineData("a.png")]
    [InlineData("a.PNG")]
    public async Task ValidPng_IsAccepted(string name) =>
        Assert.NotNull(await ImageUploadHelper.ValidateAsync(new MemoryStream(Png), name));

    [Fact]
    public async Task ValidJpegAndWebp_AreAccepted()
    {
        await ImageUploadHelper.ValidateAsync(new MemoryStream(Jpeg), "a.jpg");
        await ImageUploadHelper.ValidateAsync(new MemoryStream(Jpeg), "a.jpeg");
        await ImageUploadHelper.ValidateAsync(new MemoryStream(Webp), "a.webp");
    }

    [Theory]
    [InlineData("a.html")]
    [InlineData("a.svg")]
    [InlineData("a.exe")]
    [InlineData("noextension")]
    public async Task DisallowedExtensions_AreRejected(string name) =>
        await Assert.ThrowsAsync<ParameterValidationException>(() => ImageUploadHelper.ValidateAsync(new MemoryStream(Png), name));

    [Fact]
    public async Task HtmlRenamedToPng_IsRejected() =>
        await Assert.ThrowsAsync<ParameterValidationException>(() =>
            ImageUploadHelper.ValidateAsync(new MemoryStream("<html><script>alert(1)</script></html>"u8.ToArray()), "evil.png"));

    [Fact]
    public async Task MismatchedSignature_IsRejected() =>
        await Assert.ThrowsAsync<ParameterValidationException>(() => ImageUploadHelper.ValidateAsync(new MemoryStream(Png), "a.jpg"));

    [Fact]
    public async Task OversizedAndEmptyFiles_AreRejected()
    {
        await Assert.ThrowsAsync<ParameterValidationException>(() => ImageUploadHelper.ValidateAsync(new MemoryStream(new byte[6 * 1024 * 1024]), "a.png"));
        await Assert.ThrowsAsync<ParameterValidationException>(() => ImageUploadHelper.ValidateAsync(new MemoryStream(), "a.png"));
        await Assert.ThrowsAsync<ParameterValidationException>(() => ImageUploadHelper.ValidateAsync(null, "a.png"));
    }

    [Fact]
    public async Task ReturnedStream_StartsAtTheBeginning()
    {
        var stream = await ImageUploadHelper.ValidateAsync(new MemoryStream(Png), "a.png");

        Assert.Equal(0, stream.Position);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("https://example.com/a.png", true)]
    [InlineData("/news-banners/abc/a.png", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("data:text/html;base64,AAAA", false)]
    [InlineData("//evil.example/a.png", false)]
    [InlineData("ftp://example.com/a.png", false)]
    public void ImageReferences_MustBeHttpOrSiteRelative(string? value, bool expected) =>
        Assert.Equal(expected, ImageUploadHelper.IsSafeImageReference(value));
}
