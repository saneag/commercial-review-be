using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.DataTransferObjects.Geocoding;

namespace Intercon.Application.GeocodingManagement.SearchAddresses;

public sealed record SearchAddressesQuery(string Text) : IQuery<IReadOnlyList<AddressSuggestionDto>>;

internal sealed class SearchAddressesQueryHandler(IGeocodingService geocodingService)
    : IQueryHandler<SearchAddressesQuery, IReadOnlyList<AddressSuggestionDto>>
{
    public const int MinLength = 3;
    public const int MaxLength = 200;

    public async Task<IReadOnlyList<AddressSuggestionDto>> Handle(
        SearchAddressesQuery query, CancellationToken cancellationToken)
    {
        var text = query.Text?.Trim() ?? string.Empty;

        if (text.Length < MinLength) return [];

        return await geocodingService.SearchAsync(
            text.Length > MaxLength ? text[..MaxLength] : text,
            cancellationToken);
    }
}
