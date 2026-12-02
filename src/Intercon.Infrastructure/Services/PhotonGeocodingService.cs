using System.Globalization;
using System.Text.Json;
using Intercon.Application.Abstractions;
using Intercon.Application.DataTransferObjects.Geocoding;
using Intercon.Application.Exceptions;
using Intercon.Infrastructure.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Intercon.Infrastructure.Services;

public class PhotonGeocodingService(
    IHttpClientFactory httpClientFactory,
    IMemoryCache cache,
    IOptions<GeocodingSettings> settings) : IGeocodingService
{
    public const string HttpClientName = "photon";

    private readonly GeocodingSettings _settings = settings.Value;

    public async Task<IReadOnlyList<AddressSuggestionDto>> SearchAsync(string query, CancellationToken cancellationToken)
    {
        var text = query.Trim();
        if (text.Length == 0) return [];

        var cacheKey = $"geocoding:{text.ToLowerInvariant()}";
        if (cache.TryGetValue(cacheKey, out IReadOnlyList<AddressSuggestionDto>? cached) && cached is not null)
        {
            return cached;
        }

        var results = await FetchAsync(text, cancellationToken);
        cache.Set(cacheKey, results, TimeSpan.FromMinutes(_settings.CacheMinutes));

        return results;
    }

    private async Task<IReadOnlyList<AddressSuggestionDto>> FetchAsync(string text, CancellationToken cancellationToken)
    {
        var url = string.Create(CultureInfo.InvariantCulture,
            $"api/?q={Uri.EscapeDataString(text)}&limit={_settings.Limit}&lat={_settings.BiasLatitude}&lon={_settings.BiasLongitude}");

        try
        {
            var client = httpClientFactory.CreateClient(HttpClientName);
            using var response = await client.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);

            return Parse(document.RootElement);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException
                                          && !cancellationToken.IsCancellationRequested)
        {
            throw new ServiceUnavailableException("Address search is temporarily unavailable. Try again later.");
        }
    }

    private static IReadOnlyList<AddressSuggestionDto> Parse(JsonElement root)
    {
        var suggestions = new List<AddressSuggestionDto>();
        if (!root.TryGetProperty("features", out var features)) return suggestions;

        foreach (var feature in features.EnumerateArray())
        {
            if (!feature.TryGetProperty("geometry", out var geometry)
                || !geometry.TryGetProperty("coordinates", out var coordinates)
                || coordinates.GetArrayLength() < 2)
            {
                continue;
            }

            var label = BuildLabel(feature.TryGetProperty("properties", out var properties) ? properties : default);
            if (label.Length == 0) continue;

            // GeoJSON order is [longitude, latitude].
            suggestions.Add(new AddressSuggestionDto(label, coordinates[1].GetDouble(), coordinates[0].GetDouble()));
        }

        return suggestions
            .DistinctBy(x => x.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string BuildLabel(JsonElement properties)
    {
        if (properties.ValueKind != JsonValueKind.Object) return string.Empty;

        string? Read(string name) =>
            properties.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()?.Trim()
                : null;

        var street = Read("street");
        var streetLine = street is null
            ? null
            : string.Join(' ', new[] { street, Read("housenumber") }.Where(x => !string.IsNullOrEmpty(x)));
        var name = Read("name");

        var parts = new[] { name, streetLine, Read("city") ?? Read("county") ?? Read("state"), Read("country") }
            .Where(x => !string.IsNullOrEmpty(x))
            .Select(x => x!)
            .Distinct(StringComparer.OrdinalIgnoreCase);

        return string.Join(", ", parts);
    }
}
