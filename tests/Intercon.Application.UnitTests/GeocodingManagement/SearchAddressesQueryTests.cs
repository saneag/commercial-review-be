using Intercon.Application.Abstractions;
using Intercon.Application.DataTransferObjects.Geocoding;
using Intercon.Application.GeocodingManagement.SearchAddresses;
using NSubstitute;

namespace Intercon.Application.UnitTests.GeocodingManagement;

public class SearchAddressesQueryTests
{
    private readonly IGeocodingService _geocoding = Substitute.For<IGeocodingService>();

    [Theory]
    [InlineData("")]
    [InlineData("  ab ")]
    public async Task ShortQueries_ReturnNothing_WithoutCallingTheProvider(string text)
    {
        var result = await new SearchAddressesQueryHandler(_geocoding).Handle(new SearchAddressesQuery(text), default);

        Assert.Empty(result);
        await _geocoding.DidNotReceive().SearchAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Query_IsTrimmedAndCapped()
    {
        var suggestion = new AddressSuggestionDto("Label", 1, 2);
        _geocoding.SearchAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns([suggestion]);

        var result = await new SearchAddressesQueryHandler(_geocoding)
            .Handle(new SearchAddressesQuery("  " + new string('a', 300) + "  "), default);

        Assert.Equal(suggestion, Assert.Single(result));
        await _geocoding.Received(1).SearchAsync(
            Arg.Is<string>(s => s.Length == SearchAddressesQueryHandler.MaxLength && !s.StartsWith(' ')),
            Arg.Any<CancellationToken>());
    }
}
