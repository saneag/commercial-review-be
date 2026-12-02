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
        context.Response.Cookies.Append(AccessToken, tokens.AccessToken, Options(context, "/", SameSiteMode.Lax));
        context.Response.Cookies.Append(RefreshToken, tokens.RefreshToken, Options(context, RefreshPath, SameSiteMode.Strict));
    }

    public static void Clear(HttpContext context)
    {
        context.Response.Cookies.Delete(AccessToken, Options(context, "/", SameSiteMode.Lax));
        context.Response.Cookies.Delete(RefreshToken, Options(context, RefreshPath, SameSiteMode.Strict));
    }

    // Request.IsHttps reflects X-Forwarded-Proto only when it came from a trusted proxy.
    private static CookieOptions Options(HttpContext context, string path, SameSiteMode sameSite) => new()
    {
        HttpOnly = true,
        SameSite = sameSite,
        Secure = context.Request.IsHttps,
        Path = path,
        MaxAge = Lifetime,
    };
}
