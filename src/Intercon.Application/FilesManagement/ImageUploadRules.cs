namespace Intercon.Application.FilesManagement;

public static class ImageUploadRules
{
    public const long MaxBytes = 5 * 1024 * 1024;
    public const long MaxRequestBytes = 30 * 1024 * 1024;

    public static readonly IReadOnlySet<string> AllowedExtensions =
        new HashSet<string>(StringComparer.Ordinal) { ".jpg", ".jpeg", ".png", ".webp" };

    public static string ExtensionOf(string? fileName) =>
        Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
}
