using Intercon.Presentation.Extensions;
using Intercon.Presentation.Middleware;
using Intercon.Presentation.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Intercon.Presentation.UnitTests;

public class CsrfProtectionMiddlewareTests
{
    private static async Task<int?> RunAsync(
        string method,
        string host,
        string? origin = null,
        string? referer = null,
        string? cookie = "access_token=abc",
        string? authorization = null,
        string[]? allowedOrigins = null,
        string scheme = "https")
    {
        var http = new DefaultHttpContext();
        http.Request.Method = method;
        http.Request.Scheme = scheme;
        http.Request.Host = new HostString(host);
        if (origin is not null) http.Request.Headers.Origin = origin;
        if (referer is not null) http.Request.Headers.Referer = referer;
        if (cookie is not null) http.Request.Headers.Cookie = cookie;
        if (authorization is not null) http.Request.Headers.Authorization = authorization;

        var reached = false;
        var middleware = new CsrfProtectionMiddleware(
            _ => { reached = true; return Task.CompletedTask; },
            Microsoft.Extensions.Options.Options.Create(new CorsSettings { AllowedOrigins = allowedOrigins ?? [] }));

        await middleware.InvokeAsync(http);

        return reached ? null : http.Response.StatusCode;
    }

    [Fact]
    public async Task SameHostOrigin_IsAllowed() =>
        Assert.Null(await RunAsync("POST", "app.example.com", origin: "https://app.example.com"));

    [Fact]
    public async Task ForeignOrigin_IsRejected() =>
        Assert.Equal(403, await RunAsync("POST", "app.example.com", origin: "https://evil.example"));

    [Fact]
    public async Task RefererIsUsed_WhenOriginIsAbsent()
    {
        Assert.Null(await RunAsync("DELETE", "app.example.com", referer: "https://app.example.com/page"));
        Assert.Equal(403, await RunAsync("DELETE", "app.example.com", referer: "https://evil.example/page"));
    }

    [Fact]
    public async Task CookieRequestWithoutOriginOrReferer_IsRejected() =>
        Assert.Equal(403, await RunAsync("PUT", "app.example.com"));

    [Fact]
    public async Task NoCookieAndNoHeaders_IsAllowed() =>
        Assert.Null(await RunAsync("POST", "app.example.com", cookie: null));

    [Fact]
    public async Task BearerRequests_AreNotChecked() =>
        Assert.Null(await RunAsync("POST", "app.example.com", origin: "https://evil.example", authorization: "Bearer x"));

    [Fact]
    public async Task SafeMethods_AreNotChecked() =>
        Assert.Null(await RunAsync("GET", "app.example.com", origin: "https://evil.example"));

    [Fact]
    public async Task ConfiguredOrigin_IsAllowed() =>
        Assert.Null(await RunAsync("POST", "api.internal:8080", origin: "https://app.example.com",
            allowedOrigins: ["https://app.example.com/"]));

    [Fact]
    public async Task PortMismatch_IsRejected() =>
        Assert.Equal(403, await RunAsync("POST", "app.example.com", origin: "https://app.example.com:8443"));
}

public class SigningKeyValidationTests
{
    private static IConfiguration Config(string? key) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["JwtTokenSettings:SymmetricSecurityKey"] = key })
        .Build();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("too-short")]
    public void MissingOrShortKey_Throws(string? key) =>
        Assert.Throws<InvalidOperationException>(() => ProxyConfiguration.ValidateSigningKey(Config(key)));

    [Fact]
    public void LongEnoughKey_Passes() =>
        ProxyConfiguration.ValidateSigningKey(Config(new string('k', 32)));
}
