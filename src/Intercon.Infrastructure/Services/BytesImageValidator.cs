using Intercon.Application.Abstractions;
using Intercon.Application.FilesManagement;
using Microsoft.AspNetCore.Http;

namespace Intercon.Infrastructure.Services;

public class BytesImageValidator : IImageValidator
{
    private const int HeaderLength = 12;

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Riff = "RIFF"u8.ToArray();
    private static readonly byte[] Webp = "WEBP"u8.ToArray();

    public async Task<bool> IsValidImageAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length is <= 0 or > ImageUploadRules.MaxBytes) return false;

        var extension = ImageUploadRules.ExtensionOf(file.FileName);
        if (!ImageUploadRules.AllowedExtensions.Contains(extension)) return false;

        var header = new byte[HeaderLength];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(header, HeaderLength, throwOnEndOfStream: false, cancellationToken);

        return MatchesExtension(extension, header.AsSpan(0, read));
    }

    public static bool MatchesExtension(string extension, ReadOnlySpan<byte> header) => extension switch
    {
        ".jpg" or ".jpeg" => header.StartsWith(Jpeg),
        ".png" => header.StartsWith(Png),
        ".webp" => header.Length >= HeaderLength && header[..4].SequenceEqual(Riff) && header.Slice(8, 4).SequenceEqual(Webp),
        _ => false
    };
}
