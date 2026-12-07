using Intercon.Application.Abstractions;
using Intercon.Application.FilesManagement;
using Microsoft.AspNetCore.Http;

namespace Intercon.Infrastructure.Services;

// Store only generated names; files live in the persistent uploads volume.
public class LocalFileStorageService : IBlobStorage
{
    private readonly string root = Path.Combine(AppContext.BaseDirectory, "uploads");

    public async Task<string> UploadAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var extension = ImageUploadRules.ExtensionOf(file.FileName);
        if (!ImageUploadRules.AllowedExtensions.Contains(extension) || file.Length > ImageUploadRules.MaxBytes)
            throw new ArgumentException("Upload a JPG, PNG or WebP image of at most 5 MB.");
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
