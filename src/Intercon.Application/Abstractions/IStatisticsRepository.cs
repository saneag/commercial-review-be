using Intercon.Application.DataTransferObjects.Statistics;

namespace Intercon.Application.Abstractions;

public interface IStatisticsRepository
{
    // ownerId null means platform-wide; the rating trend only contains months that have reviews.
    Task<StatisticsDto> GetAsync(int? ownerId, DateTime trendStartUtc, CancellationToken cancellationToken);
}
