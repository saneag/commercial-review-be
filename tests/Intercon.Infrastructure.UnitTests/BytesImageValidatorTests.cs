using Intercon.Infrastructure.Services;
using Microsoft.AspNetCore.Http;

namespace Intercon.Infrastructure.UnitTests;

public class BytesImageValidatorTests
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
    private static readonly byte[] Webp = [.. "RIFF"u8, 0x24, 0, 0, 0, .. "WEBP"u8];
    private static readonly byte[] Bmp = [0x42, 0x4D, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];

    private readonly BytesImageValidator _validator = new();

    private static IFormFile File(string name, byte[] content) =>
        new FormFile(new MemoryStream(content), 0, content.Length, "file", name);

    [Theory]
    [InlineData("a.jpg")]
    [InlineData("a.JPEG")]
    public async Task Jpeg_WithJpegExtension_IsValid(string name) =>
        Assert.True(await _validator.IsValidImageAsync(File(name, Jpeg), default));

    [Fact]
    public async Task Png_And_Webp_WithMatchingExtension_AreValid()
    {
        Assert.True(await _validator.IsValidImageAsync(File("a.png", Png), default));
        Assert.True(await _validator.IsValidImageAsync(File("a.webp", Webp), default));
    }

    [Theory]
    [InlineData("a.png", "jpeg")]
    [InlineData("a.jpg", "png")]
    [InlineData("a.jpg", "webp")]
    [InlineData("a.webp", "png")]
    [InlineData("a.bmp", "bmp")]
    [InlineData("a.gif", "png")]
    [InlineData("noextension", "png")]
    public async Task ExtensionAndContentMismatch_IsRejected(string name, string content)
    {
        var bytes = content switch { "jpeg" => Jpeg, "png" => Png, "webp" => Webp, _ => Bmp };

        Assert.False(await _validator.IsValidImageAsync(File(name, bytes), default));
    }

    [Fact]
    public async Task RiffWithoutWebpMarker_IsRejected()
    {
        byte[] wav = [.. "RIFF"u8, 0x24, 0, 0, 0, .. "WAVE"u8];

        Assert.False(await _validator.IsValidImageAsync(File("a.webp", wav), default));
    }

    [Fact]
    public async Task FileOverFiveMegabytes_IsRejected()
    {
        var big = new byte[5 * 1024 * 1024 + 1];
        Png.CopyTo(big, 0);

        Assert.False(await _validator.IsValidImageAsync(File("a.png", big), default));
    }
}
