using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace Intercon.Presentation.Extensions;

public static class ProxyConfiguration
{
    public const int MinSigningKeyBytes = 32;

    private static readonly string[] DefaultTrustedNetworks =
        ["127.0.0.0/8", "::1/128", "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16"];

    public static IServiceCollection AddAppForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
    {
        var configured = configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>()
            ?.Where(entry => !string.IsNullOrWhiteSpace(entry)).ToArray() ?? [];

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            // Several trusted hops (reverse proxy, then the web container) may each append an entry.
            options.ForwardLimit = null;
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();

            foreach (var entry in configured.Length > 0 ? configured : DefaultTrustedNetworks)
            {
                Trust(options, entry.Trim());
            }
        });

        return services;
    }

    public static string[] AllowedCorsOrigins(IConfiguration configuration) =>
        configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?.Where(origin => !string.IsNullOrWhiteSpace(origin)).ToArray() ?? [];

    public static void ValidateSigningKey(IConfiguration configuration)
    {
        var key = configuration["JwtTokenSettings:SymmetricSecurityKey"];

        if (string.IsNullOrEmpty(key) || System.Text.Encoding.UTF8.GetByteCount(key) < MinSigningKeyBytes)
        {
            throw new InvalidOperationException(
                $"JwtTokenSettings:SymmetricSecurityKey must be at least {MinSigningKeyBytes} bytes long.");
        }
    }

    private static void Trust(ForwardedHeadersOptions options, string entry)
    {
        if (entry.Contains('/'))
        {
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(entry));
        }
        else
        {
            options.KnownProxies.Add(IPAddress.Parse(entry));
        }
    }
}
