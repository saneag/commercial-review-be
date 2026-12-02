using Intercon.Application.Exceptions;
using Intercon.Presentation.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;

namespace Intercon.Presentation.UnitTests;

public class TimeoutEnforcementFilterTests
{
    private static readonly DateTime Until = new(2026, 12, 3, 9, 30, 0, DateTimeKind.Utc);

    private static async Task<bool> RunAsync(string method, string path, bool active, DateTime? until = null)
    {
        var http = new DefaultHttpContext();
        http.Request.Method = method;
        http.Request.Path = path;
        if (active)
        {
            http.Items[TimeoutItemKeys.Active] = true;
            http.Items[TimeoutItemKeys.Until] = until;
            http.Items[TimeoutItemKeys.Reason] = "spam";
        }

        var context = new ActionExecutingContext(
            new ActionContext(http, new RouteData(), new ActionDescriptor()),
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            new object());
        var called = false;

        await new TimeoutEnforcementFilter().OnActionExecutionAsync(context, () =>
        {
            called = true;
            return Task.FromResult<ActionExecutedContext>(null!);
        });

        return called;
    }

    [Fact]
    public async Task Get_IsAllowedDuringTimeout() =>
        Assert.True(await RunAsync("GET", "/api/businesses", true, Until));

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task WriteMethods_AreBlockedDuringTimeout(string method)
    {
        var ex = await Assert.ThrowsAsync<ForbiddenException>(() => RunAsync(method, "/api/reviews", true, Until));

        Assert.Equal("Your account is in timeout until 2026-12-03 09:30 UTC. Reason: spam", ex.Message);
    }

    [Fact]
    public async Task NoExpiry_UsesShortMessage()
    {
        var ex = await Assert.ThrowsAsync<ForbiddenException>(() => RunAsync("POST", "/api/reviews", true));

        Assert.Equal("Your account is in timeout. Reason: spam", ex.Message);
    }

    [Fact]
    public async Task NotTimedOutOrExpired_PassesThrough()
    {
        Assert.True(await RunAsync("POST", "/api/reviews", false));
    }

    [Theory]
    [InlineData("POST", "/api/users/logout")]
    [InlineData("POST", "/api/users/refresh-token")]
    [InlineData("POST", "/api/users/login")]
    [InlineData("PUT", "/api/notifications/read-all")]
    [InlineData("POST", "/API/Notifications/5/read")]
    public async Task ExemptEndpoints_AreAllowed(string method, string path) =>
        Assert.True(await RunAsync(method, path, true, Until));

    [Fact]
    public async Task SimilarPrefix_IsNotExempt() =>
        await Assert.ThrowsAsync<ForbiddenException>(() => RunAsync("POST", "/api/notificationsx", true, Until));
}
