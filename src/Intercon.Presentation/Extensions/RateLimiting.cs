using System.Threading.RateLimiting;

namespace Intercon.Presentation.Extensions;

public static class RateLimiting
{
    public const string StrictPolicy = "strict";
    public const string RefreshPolicy = "refresh";
    public const int StrictPermitsPerMinute = 10;
    public const int RefreshPermitsPerMinute = 60;
    public const int GlobalPermitsPerMinute = 300;

    public static IServiceCollection AddAppRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(StrictPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    "strict:" + ClientKey(context),
                    _ => FixedWindow(StrictPermitsPerMinute)));

            // Every page load of a signed-out visitor probes the refresh endpoint, so it gets its own bucket.
            options.AddPolicy(RefreshPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    "refresh:" + ClientKey(context),
                    _ => FixedWindow(RefreshPermitsPerMinute)));

            // The health probe is exempt so orchestrator checks never trip the limiter.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                context.Request.Path.StartsWithSegments("/health")
                    ? RateLimitPartition.GetNoLimiter("health")
                    : RateLimitPartition.GetFixedWindowLimiter(
                        "global:" + ClientKey(context),
                        _ => FixedWindow(GlobalPermitsPerMinute)));
        });

        return services;
    }

    private static string ClientKey(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static FixedWindowRateLimiterOptions FixedWindow(int permitLimit) => new()
    {
        PermitLimit = permitLimit,
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0,
        AutoReplenishment = true
    };
}
