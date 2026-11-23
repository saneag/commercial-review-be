using Intercon.Infrastructure.Services;
using Microsoft.AspNetCore.Http;

namespace Intercon.Infrastructure.UnitTests;

public class LocalFileStorageTests
{
    [Fact]
    public async Task UploadReturnsLocalPathAndCanBeDeleted()
    {
        var storage = new LocalFileStorageService();
        await using var bytes = new MemoryStream(new byte[] { 137, 80, 78, 71 });
        var file = new FormFile(bytes, 0, bytes.Length, "image", "../../photo.png");
        var path = await storage.UploadAsync(file, default);
        try
        {
            Assert.StartsWith("/uploads/", path);
            Assert.EndsWith(".png", path);
            Assert.DoesNotContain("..", path);
            Assert.True(await storage.DeleteAsync(path, default));
            Assert.False(await storage.DeleteAsync(path, default));
        }
        finally
        {
            await storage.DeleteAsync(path, default);
        }
    }

    [Theory]
    [InlineData("/uploads/../protected.png")]
    [InlineData("/uploads/..\\protected.png")]
    [InlineData("https://example.com/image.png")]
    public async Task DeleteRejectsPathsOutsideUploads(string path)
    {
        Assert.False(await new LocalFileStorageService().DeleteAsync(path, default));
    }

    [Fact]
    public async Task UploadRejectsExecutableExtension()
    {
        await using var bytes = new MemoryStream(new byte[] { 1 });
        var file = new FormFile(bytes, 0, 1, "image", "script.html");
        await Assert.ThrowsAsync<ArgumentException>(() =>
            new LocalFileStorageService().UploadAsync(file, default));
    }
}
