using Intercon.Presentation.Extensions;
using Intercon.Presentation.Options;
using Microsoft.Extensions.Options;

namespace Intercon.Presentation.Middleware;

// Rejects cookie-authenticated writes whose Origin/Referer is not this host or a configured origin.
public sealed class CsrfProtectionMiddleware(RequestDelegate next, IOptions<CorsSettings> corsSettings)
{
    private readonly HashSet<string> _allowedOrigins = new(
        corsSettings.Value.AllowedOrigins
            .Where(origin => !string.IsNullOrWhiteSpace(origin))
            .Select(origin => origin.Trim().TrimEnd('/')),
        StringComparer.OrdinalIgnoreCase);

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsUnsafeMethod(context.Request.Method) && UsesCookieAuth(context.Request) && !IsTrustedSource(context.Request))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { title = "Forbidden", detail = "Cross-site request rejected" });
            return;
        }

        await next(context);
    }

    private static bool IsUnsafeMethod(string method) =>
        HttpMethods.IsPost(method) || HttpMethods.IsPut(method) || HttpMethods.IsPatch(method) || HttpMethods.IsDelete(method);

    // Bearer-header requests cannot be forged by a browser form, so only cookie requests are checked.
    private static bool UsesCookieAuth(HttpRequest request) =>
        !request.Headers.ContainsKey("Authorization")
        && (request.Cookies.ContainsKey(AuthCookies.AccessToken) || request.Cookies.ContainsKey(AuthCookies.RefreshToken));

    private bool IsTrustedSource(HttpRequest request)
    {
        var source = request.Headers.Origin.ToString();
        if (string.IsNullOrEmpty(source))
        {
            source = request.Headers.Referer.ToString();
        }

        if (string.IsNullOrEmpty(source) || !Uri.TryCreate(source, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return false;
        }

        if (_allowedOrigins.Contains(uri.GetLeftPart(UriPartial.Authority)))
        {
            return true;
        }

        var requestPort = request.Host.Port ?? (request.IsHttps ? 443 : 80);

        return string.Equals(uri.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase)
               && uri.Port == requestPort;
    }
}
