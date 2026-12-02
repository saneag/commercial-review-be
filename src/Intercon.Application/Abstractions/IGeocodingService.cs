using Intercon.Application.DataTransferObjects.Geocoding;

namespace Intercon.Application.Abstractions;

public interface IGeocodingService
{
    Task<IReadOnlyList<AddressSuggestionDto>> SearchAsync(string query, CancellationToken cancellationToken);
}
