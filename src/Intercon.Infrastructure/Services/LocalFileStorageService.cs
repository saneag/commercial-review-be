using Intercon.Application.Abstractions;
using Microsoft.AspNetCore.Http;

namespace Intercon.Infrastructure.Services;

// Store only generated names; files live in the persistent uploads volume.
public class LocalFileStorageService : IBlobStorage
{
    private readonly string root = Path.Combine(AppContext.BaseDirectory, "uploads");

    public async Task<string> UploadAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var extensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".avif" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!extensions.Contains(extension) || file.Length > 10 * 1024 * 1024)
            throw new ArgumentException("Upload an image of at most 10 MB.");
        Directory.CreateDirectory(root);
        var name = $"{Guid.NewGuid():N}{extension}";
        await using var stream = File.Create(Path.Combine(root, name));
        await file.CopyToAsync(stream, cancellationToken);
        return $"/uploads/{name}";
    }

    public Task<bool> DeleteAsync(string filePath, CancellationToken cancellationToken)
    {
        if (!filePath.StartsWith("/uploads/", StringComparison.Ordinal)) return Task.FromResult(false);
        var name = filePath[9..];
        if (name != Path.GetFileName(name) || name.Contains('\\')) return Task.FromResult(false);
        var path = Path.Combine(root, name);
        var exists = File.Exists(path);
        if (exists) File.Delete(path);
        return Task.FromResult(exists);
    }
}