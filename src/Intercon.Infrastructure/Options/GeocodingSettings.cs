namespace Intercon.Infrastructure.Options;

public class GeocodingSettings
{
    public string BaseUrl { get; set; } = "https://photon.komoot.io";
    public int Limit { get; set; } = 6;
    public int CacheMinutes { get; set; } = 30;
    public int TimeoutSeconds { get; set; } = 5;

    // Results near this point rank higher (Chisinau by default); it never excludes other places.
    public double BiasLatitude { get; set; } = 47.0105;
    public double BiasLongitude { get; set; } = 28.8638;
}
