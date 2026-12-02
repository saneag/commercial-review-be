using Intercon.Domain.Identity;

namespace Intercon.Presentation.Extensions;

public static class AuthCookies
{
    public const string AccessToken = "access_token";
    public const string RefreshToken = "refresh_token";

    // The refresh cookie is only sent to the auth endpoints.
    private const string RefreshPath = "/api/users";
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    public static void Append(HttpContext context, Tokens tokens)
    {
        context.Response.Cookies.Append(AccessToken, tokens.AccessToken, Options(context, "/"));
        context.Response.Cookies.Append(RefreshToken, tokens.RefreshToken, Options(context, RefreshPath));
    }

    public static void Clear(HttpContext context)
    {
        context.Response.Cookies.Delete(AccessToken, Options(context, "/"));
        context.Response.Cookies.Delete(RefreshToken, Options(context, RefreshPath));
    }

    private static CookieOptions Options(HttpContext context, string path) => new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        Secure = IsHttps(context),
        Path = path,
        MaxAge = Lifetime,
    };

    private static bool IsHttps(HttpContext context) =>
        context.Request.IsHttps
        || string.Equals(context.Request.Headers["X-Forwarded-Proto"], "https", StringComparison.OrdinalIgnoreCase);
}
