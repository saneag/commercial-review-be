namespace Intercon.Presentation.Extensions;

public static class VersionEndpoint
{
    public static VersionInfo Read(string environment, Func<string, string?> getVariable)
    {
        return new VersionInfo(
            Normalize(getVariable("GIT_COMMIT")) ?? "unknown",
            NormalizeUtc(getVariable("BUILT_AT")),
            environment);
    }

    // Always returns a UTC ISO string, or null when the value is empty or invalid.
    private static string? NormalizeUtc(string? value)
    {
        return DateTimeOffset.TryParse(value, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture)
            : null;
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static IEndpointRouteBuilder MapVersion(this IEndpointRouteBuilder app, string environment)
    {
        var info = Read(environment, Environment.GetEnvironmentVariable);
        // /api/version is the path reachable through the frontend proxy.
        app.MapGet("/version", () => Results.Ok(info)).AllowAnonymous();
        app.MapGet("/api/version", () => Results.Ok(info)).AllowAnonymous();
        return app;
    }
}

public sealed record VersionInfo(string Commit, string? BuiltAt, string Environment);
