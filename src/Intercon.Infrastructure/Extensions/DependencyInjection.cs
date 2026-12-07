using Intercon.Application.Abstractions;
using Intercon.Infrastructure.Options;
using Intercon.Infrastructure.Persistence;
using Intercon.Infrastructure.Persistence.DataSeeder;
using Intercon.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Intercon.Infrastructure.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<AzureBlobStorageSettings>(configuration.GetSection(nameof(AzureBlobStorageSettings)));
        services.Configure<GeocodingSettings>(configuration.GetSection("Geocoding"));
        services.AddMemoryCache();
        services.AddHttpClient(PhotonGeocodingService.HttpClientName, (provider, client) =>
        {
            var geocoding = provider.GetRequiredService<IOptions<GeocodingSettings>>().Value;
            client.BaseAddress = new Uri(geocoding.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(geocoding.TimeoutSeconds);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("commercial-review");
        });

        services.AddDbContext<InterconDbContext>(options =>
        {
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"));

        });

        //services.AddScoped<ITokenService, JwtTokenService>();

        //add scoped life time for all classes and interfaces from Infrastructure module
        services.Scan(
            selector => selector
                .FromAssemblies(AssemblyReference.Assembly)
                .AddClasses(false)
                .AsImplementedInterfaces()
                .WithScopedLifetime()
        );

        services.AddScoped<DataBaseSeeder>();

        return services;
    }
}
