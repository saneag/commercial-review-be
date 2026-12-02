using System.Net;
using System.Text;
using Intercon.Application.Exceptions;
using Intercon.Infrastructure.Options;
using Intercon.Infrastructure.Services;
using Microsoft.Extensions.Caching.Memory;
using NSubstitute;

namespace Intercon.Infrastructure.UnitTests;

public class PhotonGeocodingServiceTests
{
    private const string Body = """
        {"features":[
          {"geometry":{"coordinates":[28.7844,46.9955]},
           "properties":{"name":"Police Academy","street":"Strada Sfanta Vineri","housenumber":"7","city":"Chisinau","country":"Moldova"}},
          {"geometry":{"coordinates":[28.9362,46.9782]},
           "properties":{"name":"Strada Stefan cel Mare","city":"Bubuieci","country":"Moldova"}},
          {"geometry":{"coordinates":[28.9363,46.9783]},
           "properties":{"name":"strada stefan cel mare","city":"Bubuieci","country":"Moldova"}},
          {"geometry":{"coordinates":[1.0]},"properties":{"name":"Broken"}},
          {"geometry":{"coordinates":[1.0,2.0]},"properties":{}}
        ]}
        """;

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!);

            return Task.FromResult(respond(request));
        }
    }

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static PhotonGeocodingService Create(StubHandler handler)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(PhotonGeocodingService.HttpClientName)
            .Returns(new HttpClient(handler) { BaseAddress = new Uri("https://photon.test/") });

        return new PhotonGeocodingService(
            factory,
            new MemoryCache(new MemoryCacheOptions()),
            Microsoft.Extensions.Options.Options.Create(new GeocodingSettings()));
    }

    [Fact]
    public async Task Search_MapsFeaturesToLabelledSuggestions_SkippingBrokenAndDuplicateOnes()
    {
        var service = Create(new StubHandler(_ => Json(Body)));

        var results = await service.SearchAsync("stefan", default);

        Assert.Equal(2, results.Count);
        Assert.Equal("Police Academy, Strada Sfanta Vineri 7, Chisinau, Moldova", results[0].Label);
        Assert.Equal(46.9955, results[0].Latitude);
        Assert.Equal(28.7844, results[0].Longitude);
        Assert.Equal("Strada Stefan cel Mare, Bubuieci, Moldova", results[1].Label);
    }

    [Fact]
    public async Task Search_SendsEscapedQueryWithLocationBias()
    {
        var handler = new StubHandler(_ => Json(Body));

        await Create(handler).SearchAsync("Str. Ștefan & Co", default);

        var url = Assert.Single(handler.Requests).AbsoluteUri;
        Assert.Contains("q=Str.%20%C8%98tefan%20%26%20Co", url);
        Assert.Contains("lat=47.0105", url);
        Assert.Contains("lon=28.8638", url);
    }

    [Fact]
    public async Task Search_CachesResultsCaseInsensitively()
    {
        var handler = new StubHandler(_ => Json(Body));
        var service = Create(handler);

        await service.SearchAsync("Stefan", default);
        await service.SearchAsync("  stefan ", default);

        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task Search_ProviderFailure_IsReportedAsUnavailable_AndNotCached()
    {
        var fail = true;
        var handler = new StubHandler(_ => fail ? Json("", HttpStatusCode.TooManyRequests) : Json(Body));
        var service = Create(handler);

        await Assert.ThrowsAsync<ServiceUnavailableException>(() => service.SearchAsync("stefan", default));

        fail = false;
        Assert.Equal(2, (await service.SearchAsync("stefan", default)).Count);
    }

    [Fact]
    public async Task Search_MalformedResponse_IsReportedAsUnavailable()
    {
        var service = Create(new StubHandler(_ => Json("<html>oops</html>")));

        await Assert.ThrowsAsync<ServiceUnavailableException>(() => service.SearchAsync("stefan", default));
    }
}
