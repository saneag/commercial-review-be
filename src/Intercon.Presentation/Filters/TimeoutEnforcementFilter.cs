using Intercon.Application.Exceptions;
using Intercon.Application.UsersManagement;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Intercon.Presentation.Filters;

public static class TimeoutItemKeys
{
    public const string Active = "Timeout.Active";
    public const string Until = "Timeout.Until";
    public const string Reason = "Timeout.Reason";
}

// A timed-out user can browse but not write; state is placed in HttpContext.Items by the JWT validation.
public sealed class TimeoutEnforcementFilter : IAsyncActionFilter
{
    private static readonly string[] ExemptWritePaths =
        ["/api/users/logout", "/api/users/refresh-token", "/api/users/login"];

    private const string NotificationsPrefix = "/api/notifications";

    public Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;

        if (http.Items[TimeoutItemKeys.Active] is true && IsWrite(http.Request.Method) && !IsExempt(http.Request.Path.Value))
        {
            var until = http.Items[TimeoutItemKeys.Until] as DateTime?;
            var reason = http.Items[TimeoutItemKeys.Reason] as string;

            throw new ForbiddenException(UserTimeouts.BlockedMessage(until, reason));
        }

        return next();
    }

    private static bool IsWrite(string method) =>
        HttpMethods.IsPost(method) || HttpMethods.IsPut(method) || HttpMethods.IsPatch(method) || HttpMethods.IsDelete(method);

    private static bool IsExempt(string? path)
    {
        var normalized = (path ?? string.Empty).TrimEnd('/');

        return normalized.Equals(NotificationsPrefix, StringComparison.OrdinalIgnoreCase)
               || normalized.StartsWith(NotificationsPrefix + "/", StringComparison.OrdinalIgnoreCase)
               || ExemptWritePaths.Contains(normalized, StringComparer.OrdinalIgnoreCase);
    }
}
